using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Reports.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Reports.Queries.GetAgingReport;

public sealed class GetAgingReportQueryHandler : IQueryHandler<GetAgingReportQuery, AgingReportDto>
{
    private readonly IFinanceDbContext _db;

    public GetAgingReportQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<AgingReportDto> Handle(GetAgingReportQuery request, CancellationToken cancellationToken)
    {
        var asOf = request.AsOf ?? DateOnly.FromDateTime(TurkeyTime.FromUtc(DateTime.UtcNow));

        var query = _db.Invoices
            .AsNoTracking()
            .Where(i =>
                i.InvoiceType == request.InvoiceType
                && i.Status == InvoiceStatus.Issued
                && i.PaymentStatus != InvoicePaymentStatus.Paid);

        if (request.CustomerId is { } customerId)
        {
            query = query.Where(i => i.CustomerId == customerId);
        }

        if (!string.IsNullOrWhiteSpace(request.Currency))
        {
            var currency = request.Currency.Trim().ToUpperInvariant();
            query = query.Where(i => i.Currency == currency);
        }

        var openInvoices = await query
            .Select(i => new
            {
                i.CustomerId,
                CustomerName = i.CustomerName ?? i.Party.Name,
                i.Currency,
                i.ExchangeRate,
                i.InvoiceDate,
                i.DueDate,
                i.PayableTotal,
                i.PaidAmount
            })
            .ToListAsync(cancellationToken);

        var items = openInvoices
            .Select(i =>
            {
                var remaining = Math.Max(0m, MoneyAmount.Round2(i.PayableTotal - i.PaidAmount));
                var remainingTry = MoneyAmount.Round2(remaining * i.ExchangeRate);
                var dueDate = DateOnly.FromDateTime(i.DueDate ?? i.InvoiceDate);
                var overdueDays = asOf.DayNumber - dueDate.DayNumber;
                return new
                {
                    i.CustomerId,
                    i.CustomerName,
                    i.Currency,
                    Remaining = remaining,
                    RemainingTry = remainingTry,
                    OverdueDays = overdueDays
                };
            })
            .Where(i => i.Remaining > 0m)
            .ToList();

        var sumCurrentTry = MoneyAmount.Round2(items.Where(i => i.OverdueDays <= 0).Sum(i => i.RemainingTry));
        var sum1To30Try = MoneyAmount.Round2(items.Where(i => i.OverdueDays is >= 1 and <= 30).Sum(i => i.RemainingTry));
        var sum31To60Try = MoneyAmount.Round2(items.Where(i => i.OverdueDays is >= 31 and <= 60).Sum(i => i.RemainingTry));
        var sum61To90Try = MoneyAmount.Round2(items.Where(i => i.OverdueDays is >= 61 and <= 90).Sum(i => i.RemainingTry));
        var sum90PlusTry = MoneyAmount.Round2(items.Where(i => i.OverdueDays > 90).Sum(i => i.RemainingTry));
        var totalTry = MoneyAmount.Round2(sumCurrentTry + sum1To30Try + sum31To60Try + sum61To90Try + sum90PlusTry);

        var summaryTry = new AgingBucketTotals(
            sumCurrentTry,
            sum1To30Try,
            sum31To60Try,
            sum61To90Try,
            sum90PlusTry,
            totalTry);

        var rows = items
            .GroupBy(i => new { i.CustomerId, i.Currency })
            .Select(g =>
            {
                var current = MoneyAmount.Round2(g.Where(x => x.OverdueDays <= 0).Sum(x => x.Remaining));
                var d1To30 = MoneyAmount.Round2(g.Where(x => x.OverdueDays is >= 1 and <= 30).Sum(x => x.Remaining));
                var d31To60 = MoneyAmount.Round2(g.Where(x => x.OverdueDays is >= 31 and <= 60).Sum(x => x.Remaining));
                var d61To90 = MoneyAmount.Round2(g.Where(x => x.OverdueDays is >= 61 and <= 90).Sum(x => x.Remaining));
                var d90Plus = MoneyAmount.Round2(g.Where(x => x.OverdueDays > 90).Sum(x => x.Remaining));
                var total = MoneyAmount.Round2(current + d1To30 + d31To60 + d61To90 + d90Plus);
                var rowTotalTry = MoneyAmount.Round2(g.Sum(x => x.RemainingTry));
                var name = g.Select(x => x.CustomerName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));

                return new AgingCustomerRowDto(
                    g.Key.CustomerId,
                    name,
                    g.Key.Currency,
                    current,
                    d1To30,
                    d31To60,
                    d61To90,
                    d90Plus,
                    total,
                    rowTotalTry,
                    g.Count());
            })
            .OrderByDescending(r => r.TotalTry)
            .ThenBy(r => r.CustomerName)
            .ToList();

        return new AgingReportDto(request.InvoiceType, asOf, summaryTry, rows);
    }
}
