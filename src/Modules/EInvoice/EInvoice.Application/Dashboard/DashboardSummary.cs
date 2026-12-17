using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using EInvoice.Domain;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Dashboard;

/// <param name="ExpiringSoon">Of those, how many have less than <see cref="DashboardSummaryHandler.ExpiryWarning"/> left to answer.</param>
public record AwaitingAnswerDto(int Count, int ExpiringSoon);

public record PeriodTotalsDto(int Count, decimal TotalTry, IReadOnlyList<FinanceCurrencyTotal> ByCurrency);

public record MonthlyCountsDto(int Month, int SalesInvoices, int PurchaseInvoices, int OutgoingDespatches);

public static class RecentDocumentKinds
{
    public const string OutgoingInvoice = "outgoingInvoice";
    public const string IncomingInvoice = "incomingInvoice";
    public const string OutgoingDespatch = "outgoingDespatch";
    public const string IncomingDespatch = "incomingDespatch";
}

/// <param name="Kind">One of <see cref="RecentDocumentKinds"/>.</param>
/// <param name="Status">The document's own status in its module: Finance's for outgoing, the inbox's for incoming.</param>
/// <param name="SubmissionStatus">For an outgoing document sent as an e-document, its <see cref="Domain.SubmissionStatus"/>.</param>
/// <param name="DocumentType">For an outgoing invoice: 0 paper, 1 e-invoice, 2 e-archive.</param>
public record RecentDocumentDto(
    Guid Id,
    string Kind,
    string? DocumentNumber,
    string? Counterparty,
    DateTime Date,
    int Status,
    int? SubmissionStatus,
    int? DocumentType
);

/// <summary>
/// What the dashboard shows. A section the user may not see is null (counters) or empty (lists): finance.read
/// gives the invoice and despatch figures, einvoice.read the inbox and submission ones.
/// </summary>
public record DashboardSummaryDto(
    AwaitingAnswerDto? IncomingInvoicesAwaitingAnswer,
    int? IncomingDespatchesAwaitingAnswer,
    int? FailedSubmissions,
    int? DraftInvoices,
    PeriodTotalsDto? ThisMonthSales,
    PeriodTotalsDto? ThisMonthPurchases,
    IReadOnlyList<MonthlyCountsDto> Monthly,
    IReadOnlyList<RecentDocumentDto> Recent
);

/// <summary>
/// The dashboard of the company in the caller's token. It lives here because this module already reads Finance
/// through Finance.Contracts; Finance knows nothing of e-documents.
/// </summary>
public record GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>, IEInvoiceRequest;

public class DashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    public const int RecentCount = 10;

    /// <summary>A commercial invoice with less than this left to answer is counted as expiring soon.</summary>
    public static readonly TimeSpan ExpiryWarning = TimeSpan.FromDays(2);

    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    private readonly IEInvoiceDbContext _db;
    private readonly IFinanceDashboardReader _finance;
    private readonly ICurrentUserService _user;
    private readonly TimeProvider _time;

    public DashboardSummaryHandler(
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

        if (seesFinance)
        {
            var today = DateOnly.FromDateTime(now + TurkeyOffset);
            var finance = await _finance.GetAsync(today, RecentCount, cancellationToken);
            drafts = finance.DraftSalesInvoices;
            sales = ToDto(finance.ThisMonthSales);
            purchases = ToDto(finance.ThisMonthPurchases);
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
            recent.OrderByDescending(d => d.Date).ToList()
        );
    }

    private static PeriodTotalsDto ToDto(FinancePeriodTotals t) => new(t.Count, t.TotalTry, t.ByCurrency);
}
