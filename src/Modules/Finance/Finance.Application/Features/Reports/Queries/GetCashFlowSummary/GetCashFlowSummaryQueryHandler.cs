using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Reports.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Reports.Queries.GetCashFlowSummary;

public sealed class GetCashFlowSummaryQueryHandler : IQueryHandler<GetCashFlowSummaryQuery, CashFlowSummaryDto>
{
    private readonly IFinanceDbContext _db;

    public GetCashFlowSummaryQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CashFlowSummaryDto> Handle(GetCashFlowSummaryQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(TurkeyTime.FromUtc(DateTime.UtcNow));
        var asOf = request.AsOf ?? today;
        var to = request.To ?? asOf;
        var from = request.From ?? new DateOnly(to.Year, to.Month, 1);

        var accounts = await _db.FinancialAccounts
            .AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.AccountType)
            .ThenBy(a => a.Currency)
            .ThenBy(a => a.Name)
            .Select(a => new CashAccountBalanceDto(a.Id, a.Name, a.AccountType, a.Currency, a.CurrentBalance))
            .ToListAsync(cancellationToken);

        var balancesByCurrency = accounts
            .GroupBy(a => a.Currency)
            .Select(g => new CurrencyAccountTotalDto(
                g.Key,
                g.Count(),
                MoneyAmount.Round2(g.Sum(a => a.CurrentBalance))))
            .OrderBy(c => c.Currency)
            .ToList();

        var fromUtc = TurkeyTime.StartOfDayUtc(from);
        var toExclusiveUtc = TurkeyTime.StartOfDayUtc(to.AddDays(1));

        var flows = await _db.FinancialTransactions
            .AsNoTracking()
            .Where(t =>
                !t.IsReversed
                && t.TransactionDate >= fromUtc
                && t.TransactionDate < toExclusiveUtc
                && (t.TransactionType == FinancialTransactionType.Collection
                    || t.TransactionType == FinancialTransactionType.Payment
                    || t.TransactionType == FinancialTransactionType.Income
                    || t.TransactionType == FinancialTransactionType.Expense))
            .GroupBy(t => new { t.TransactionType, t.Currency })
            .Select(g => new
            {
                g.Key.TransactionType,
                g.Key.Currency,
                Total = g.Sum(t => t.Amount),
                TotalTry = g.Sum(t => t.TryAmount)
            })
            .ToListAsync(cancellationToken);

        decimal SumTry(FinancialTransactionType type) =>
            MoneyAmount.Round2(flows.Where(f => f.TransactionType == type).Sum(f => f.TotalTry));

        var collectionsTry = SumTry(FinancialTransactionType.Collection);
        var paymentsTry = SumTry(FinancialTransactionType.Payment);
        var incomeTry = SumTry(FinancialTransactionType.Income);
        var expenseTry = SumTry(FinancialTransactionType.Expense);
        var inflowsTry = MoneyAmount.Round2(collectionsTry + incomeTry);
        var outflowsTry = MoneyAmount.Round2(paymentsTry + expenseTry);
        var netFlowTry = MoneyAmount.Round2(inflowsTry - outflowsTry);

        var periodByCurrency = flows
            .GroupBy(f => f.Currency)
            .Select(g =>
            {
                var col = MoneyAmount.Round2(g.Where(x => x.TransactionType == FinancialTransactionType.Collection).Sum(x => x.Total));
                var pay = MoneyAmount.Round2(g.Where(x => x.TransactionType == FinancialTransactionType.Payment).Sum(x => x.Total));
                var inc = MoneyAmount.Round2(g.Where(x => x.TransactionType == FinancialTransactionType.Income).Sum(x => x.Total));
                var exp = MoneyAmount.Round2(g.Where(x => x.TransactionType == FinancialTransactionType.Expense).Sum(x => x.Total));
                return new CurrencyCashFlowDto(g.Key, col, pay, inc, exp, MoneyAmount.Round2((col + inc) - (pay + exp)));
            })
            .OrderBy(c => c.Currency)
            .ToList();

        var openInvoices = await _db.Invoices
            .AsNoTracking()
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
            var remaining = Math.Max(0m, MoneyAmount.Round2(inv.PayableTotal - inv.PaidAmount));
            if (remaining <= 0m)
            {
                continue;
            }

            var remainingTry = MoneyAmount.Round2(remaining * inv.ExchangeRate);
            var isOverdue = DateOnly.FromDateTime(inv.DueDate ?? inv.InvoiceDate) < asOf;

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

        return new CashFlowSummaryDto(
            from,
            to,
            asOf,
            collectionsTry,
            paymentsTry,
            incomeTry,
            expenseTry,
            inflowsTry,
            outflowsTry,
            netFlowTry,
            MoneyAmount.Round2(receivablesTry),
            MoneyAmount.Round2(payablesTry),
            MoneyAmount.Round2(overdueReceivablesTry),
            MoneyAmount.Round2(overduePayablesTry),
            balancesByCurrency,
            accounts,
            periodByCurrency);
    }
}
