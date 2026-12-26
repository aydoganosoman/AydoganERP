using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Dashboard.Dtos;
using EInvoice.Domain;
using EInvoice.Domain.Enums;
using Finance.Contracts;
using Finance.Contracts.Enums;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.Dashboard.Queries.GetDashboardSummary;

public class GetDashboardSummaryQueryHandler : IQueryHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    public const int RecentCount = 10;

    /// <summary>A commercial invoice with less than this left to answer is counted as expiring soon.</summary>
    public static readonly TimeSpan ExpiryWarning = TimeSpan.FromDays(2);

    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    private readonly IEInvoiceDbContext _db;
    private readonly IFinanceDashboardReader _finance;
    private readonly ICurrentUserService _user;
    private readonly TimeProvider _time;

    public GetDashboardSummaryQueryHandler(
        IEInvoiceDbContext db,
        IFinanceDashboardReader finance,
        ICurrentUserService user,
        TimeProvider time
    )
    {
        _db = db;
        _finance = finance;
        _user = user;
        _time = time;
    }

    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var seesFinance = _user.Permissions.Contains("finance.read");
        var seesEDocuments = _user.Permissions.Contains("einvoice.read");

        AwaitingAnswerDto? awaitingInvoices = null;
        int? awaitingDespatches = null;
        int? failed = null;
        var recent = new List<RecentDocumentDto>();

        if (seesEDocuments)
        {
            // The answer period runs from receipt, so one received before this point is near its deadline.
            var warnAfter = now - IncomingInvoice.AnswerPeriod + ExpiryWarning;
            var deadlinePassed = now - IncomingInvoice.AnswerPeriod;
            var awaiting = _db.IncomingInvoices.AsNoTracking().Where(i => i.Status == IncomingInvoiceStatus.AwaitingAnswer);
            awaitingInvoices = new AwaitingAnswerDto(
                await awaiting.CountAsync(cancellationToken),
                await awaiting.CountAsync(i => i.ReceivedAt <= warnAfter && i.ReceivedAt >= deadlinePassed, cancellationToken)
            );
            awaitingDespatches = await _db
                .IncomingDespatches.AsNoTracking()
                .CountAsync(d => d.Status == IncomingDespatchStatus.AwaitingReceipt, cancellationToken);
            failed = await _db
                .Submissions.AsNoTracking()
                .CountAsync(s => s.Status == SubmissionStatus.Failed || s.Status == SubmissionStatus.Rejected, cancellationToken);

            recent.AddRange(
                (
                    await _db
                        .IncomingInvoices.AsNoTracking()
                        .OrderByDescending(i => i.ReceivedAt)
                        .Take(RecentCount)
                        .Select(i => new
                        {
                            i.Id,
                            i.DocumentNumber,
                            i.SenderName,
                            i.ReceivedAt,
                            i.Status
                        })
                        .ToListAsync(cancellationToken)
                ).Select(i => new RecentDocumentDto(
                    i.Id,
                    RecentDocumentKinds.IncomingInvoice,
                    i.DocumentNumber,
                    i.SenderName,
                    i.ReceivedAt,
                    (int)i.Status,
                    null,
                    null
                ))
            );
            recent.AddRange(
                (
                    await _db
                        .IncomingDespatches.AsNoTracking()
                        .OrderByDescending(d => d.ReceivedAt)
                        .Take(RecentCount)
                        .Select(d => new
                        {
                            d.Id,
                            d.DocumentNumber,
                            d.SenderName,
                            d.ReceivedAt,
                            d.Status
                        })
                        .ToListAsync(cancellationToken)
                ).Select(d => new RecentDocumentDto(
                    d.Id,
                    RecentDocumentKinds.IncomingDespatch,
                    d.DocumentNumber,
                    d.SenderName,
                    d.ReceivedAt,
                    (int)d.Status,
                    null,
                    null
                ))
            );
        }

        int? drafts = null;
        PeriodTotalsDto? sales = null;
        PeriodTotalsDto? purchases = null;
        IReadOnlyList<MonthlyCountsDto> monthly = [];
        FinanceCashOverview? cashOverview = null;

        if (seesFinance)
        {
            var today = DateOnly.FromDateTime(now + TurkeyOffset);
            var finance = await _finance.GetAsync(today, RecentCount, cancellationToken);
            drafts = finance.DraftSalesInvoices;
            sales = ToDto(finance.ThisMonthSales);
            purchases = ToDto(finance.ThisMonthPurchases);
            cashOverview = finance.CashOverview;
            monthly = finance
                .Monthly.Select(m => new MonthlyCountsDto(m.Month, m.SalesInvoices, m.PurchaseInvoices, m.OutgoingDespatches))
                .ToList();

            var ids = finance.RecentOutgoing.Select(d => d.Id).ToList();
            var submissions = seesEDocuments
                ? await _db
                    .Submissions.AsNoTracking()
                    .Where(s => ids.Contains(s.InvoiceId))
                    .Select(s => new { s.InvoiceId, s.Status })
                    .ToDictionaryAsync(s => s.InvoiceId, s => (int?)s.Status, cancellationToken)
                : [];

            recent.AddRange(
                finance.RecentOutgoing.Select(d => new RecentDocumentDto(
                    d.Id,
                    d.Kind == OutgoingDocumentKind.Invoice
                        ? RecentDocumentKinds.OutgoingInvoice
                        : RecentDocumentKinds.OutgoingDespatch,
                    d.DocumentNumber,
                    d.CounterpartyName,
                    d.DocumentDate,
                    d.Status,
                    submissions.GetValueOrDefault(d.Id),
                    d.Kind == OutgoingDocumentKind.Invoice ? d.DocumentType : null
                ))
            );
        }

        return new DashboardSummaryDto(
            awaitingInvoices,
            awaitingDespatches,
            failed,
            drafts,
            sales,
            purchases,
            monthly,
            recent.OrderByDescending(d => d.Date).ToList(),
            cashOverview
        );
    }

    private static PeriodTotalsDto ToDto(FinancePeriodTotals t) => new(t.Count, t.TotalTry, t.ByCurrency);
}
