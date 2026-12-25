using BuildingBlocks.Domain.Common;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Finance.Contracts.Enums;
using Finance.Domain.Enums;

namespace Finance.Infrastructure.Services;

public class FinanceDashboardReader : IFinanceDashboardReader
{
    private readonly FinanceDbContext _db;

    public FinanceDashboardReader(FinanceDbContext db) => _db = db;

    public async Task<FinanceDashboard> GetAsync(DateOnly today, int recentCount, CancellationToken cancellationToken = default)
    {
        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            // Document dates are Turkish calendar dates stored at midnight UTC, so the bounds are too.
            var yearStart = new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);
            var yearEnd = yearStart.AddYears(1);
            // A despatch is dated with a real instant, so its bounds and month are those of the Turkish day.
            var despatchYearStart = yearStart - TurkeyTime.Offset;
            var despatchYearEnd = yearEnd - TurkeyTime.Offset;
            var offsetHours = TurkeyTime.Offset.TotalHours;

            var invoices = _db.Invoices.AsNoTracking();
            var drafts = await invoices.CountAsync(
                i => i.InvoiceType == InvoiceType.Outgoing && i.Status == InvoiceStatus.Draft,
                cancellationToken
            );

            var thisMonth = await invoices
                .Where(i => i.Status == InvoiceStatus.Issued && i.InvoiceDate >= monthStart && i.InvoiceDate < monthEnd)
                .GroupBy(i => new { i.InvoiceType, i.Currency })
                .Select(g => new
                {
                    g.Key.InvoiceType,
                    g.Key.Currency,
                    Count = g.Count(),
                    Total = g.Sum(i => i.Total),
                    TotalTry = g.Sum(i => i.Total * i.ExchangeRate),
                })
                .ToListAsync(cancellationToken);

            FinancePeriodTotals Totals(InvoiceType type)
            {
                var rows = thisMonth.Where(r => r.InvoiceType == type).OrderBy(r => r.Currency).ToList();
                return new FinancePeriodTotals(
                    rows.Sum(r => r.Count),
                    Math.Round(rows.Sum(r => r.TotalTry), 2),
                    rows.Select(r => new FinanceCurrencyTotal(r.Currency, r.Count, r.Total)).ToList()
                );
            }

            var invoiceMonths = await invoices
                .Where(i => i.Status == InvoiceStatus.Issued && i.InvoiceDate >= yearStart && i.InvoiceDate < yearEnd)
                .GroupBy(i => new { i.InvoiceType, i.InvoiceDate.Month })
                .Select(g => new
                {
                    g.Key.InvoiceType,
                    g.Key.Month,
                    Count = g.Count()
                })
                .ToListAsync(cancellationToken);
            var despatchMonths = await _db
                .Despatches.AsNoTracking()
                .Where(d => d.Status == DespatchStatus.Issued && d.DespatchDate >= despatchYearStart && d.DespatchDate < despatchYearEnd)
                .GroupBy(d => d.DespatchDate.AddHours(offsetHours).Month)
                .Select(g => new { Month = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var monthly = Enumerable
                .Range(1, today.Month)
                .Select(m => new FinanceMonthlyCounts(
                    m,
                    invoiceMonths.Where(r => r.Month == m && r.InvoiceType == InvoiceType.Outgoing).Sum(r => r.Count),
                    invoiceMonths.Where(r => r.Month == m && r.InvoiceType == InvoiceType.Incoming).Sum(r => r.Count),
                    despatchMonths.Where(r => r.Month == m).Sum(r => r.Count)
                ))
                .ToList();

            var recentInvoices = await invoices
                .Where(i => i.InvoiceType == InvoiceType.Outgoing)
                .OrderByDescending(i => i.InvoiceDate)
                .ThenByDescending(i => i.IssueTime)
                .ThenByDescending(i => i.DocumentNumber)
                .Take(recentCount)
                .Select(i => new
                {
                    i.Id,
                    i.DocumentNumber,
                    i.CustomerName,
                    i.InvoiceDate,
                    i.IssueTime,
                    i.Status,
                    i.DocumentType
                })
                .ToListAsync(cancellationToken);
            var recentDespatches = await _db
                .Despatches.AsNoTracking()
                .OrderByDescending(d => d.DespatchDate)
                .ThenByDescending(d => d.DocumentNumber)
                .Take(recentCount)
                .Select(d => new
                {
                    d.Id,
                    d.DocumentNumber,
                    d.CustomerName,
                    d.DespatchDate,
                    d.Status
                })
                .ToListAsync(cancellationToken);

            var recent = recentInvoices
                .Select(i => new OutgoingDocumentSummary(
                    i.Id,
                    OutgoingDocumentKind.Invoice,
                    i.DocumentNumber,
                    i.CustomerName,
                    TurkeyTime.InstantOf(i.InvoiceDate, i.IssueTime),
                    (int)i.Status,
                    (int)i.DocumentType
                ))
                .Concat(
                    recentDespatches.Select(d => new OutgoingDocumentSummary(
                        d.Id,
                        OutgoingDocumentKind.Despatch,
                        d.DocumentNumber,
                        d.CustomerName,
                        // A despatch is dated with a real UTC instant, unlike an invoice's calendar date.
                        DateTime.SpecifyKind(d.DespatchDate, DateTimeKind.Utc),
                        (int)d.Status,
                        0
                    ))
                )
                .OrderByDescending(d => d.DocumentDate)
                .Take(recentCount)
                .ToList();

            var activeAccountBalances = await _db.FinancialAccounts
                .AsNoTracking()
                .Where(a => a.IsActive)
                .GroupBy(a => a.Currency)
                .Select(g => new
                {
                    Currency = g.Key,
                    AccountCount = g.Count(),
                    TotalBalance = g.Sum(a => a.CurrentBalance)
                })
                .OrderBy(c => c.Currency)
                .ToListAsync(cancellationToken);

            var openInvoices = await invoices
                .Where(i => i.Status == InvoiceStatus.Issued && i.PaymentStatus != InvoicePaymentStatus.Paid)
                .Select(i => new
                {
                    i.InvoiceType,
                    i.InvoiceDate,
                    i.DueDate,
                    i.PayableTotal,
                    i.PaidAmount,
                    i.ExchangeRate
                })
                .ToListAsync(cancellationToken);

            decimal receivablesTry = 0m;
            decimal payablesTry = 0m;
            decimal overdueReceivablesTry = 0m;
            decimal overduePayablesTry = 0m;
            foreach (var inv in openInvoices)
            {
                var remaining = Math.Max(0m, Math.Round(inv.PayableTotal - inv.PaidAmount, 2, MidpointRounding.AwayFromZero));
                if (remaining <= 0m)
                {
                    continue;
                }

                var remainingTry = Math.Round(remaining * inv.ExchangeRate, 2, MidpointRounding.AwayFromZero);
                var isOverdue = DateOnly.FromDateTime(inv.DueDate ?? inv.InvoiceDate) < today;
                if (inv.InvoiceType == InvoiceType.Outgoing)
                {
                    receivablesTry += remainingTry;
                    if (isOverdue)
                    {
                        overdueReceivablesTry += remainingTry;
                    }
                }
                else
                {
                    payablesTry += remainingTry;
                    if (isOverdue)
                    {
                        overduePayablesTry += remainingTry;
                    }
                }
            }

            var cashOverview = new FinanceCashOverview(
                activeAccountBalances
                    .Select(c => new FinanceAccountCurrencyBalance(c.Currency, c.AccountCount, Math.Round(c.TotalBalance, 2)))
                    .ToList(),
                Math.Round(receivablesTry, 2),
                Math.Round(payablesTry, 2),
                Math.Round(overdueReceivablesTry, 2),
                Math.Round(overduePayablesTry, 2));

            return new FinanceDashboard(
                drafts,
                Totals(InvoiceType.Outgoing),
                Totals(InvoiceType.Incoming),
                monthly,
                recent,
                cashOverview);
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    private static string CurrencyName(string currency) => currency;
}
