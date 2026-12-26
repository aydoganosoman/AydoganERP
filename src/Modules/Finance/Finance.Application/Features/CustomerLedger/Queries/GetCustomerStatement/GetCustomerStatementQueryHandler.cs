using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CustomerLedger.Queries.GetCustomerStatement;

public sealed class GetCustomerStatementQueryHandler : IQueryHandler<GetCustomerStatementQuery, CustomerStatementDto>
{
    private readonly IFinanceDbContext _db;

    public GetCustomerStatementQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CustomerStatementDto> Handle(GetCustomerStatementQuery request, CancellationToken cancellationToken)
    {
        var currency = CurrencyCodes.Normalize(request.Currency);
        var baseQuery = _db.CustomerLedgerEntries
            .AsNoTracking()
            .Where(e => e.CustomerId == request.CustomerId && e.Currency == currency);

        if (request.Scope == LedgerDocumentScope.OfficialOnly)
        {
            baseQuery = baseQuery.Where(e => e.IsOfficial);
        }
        else if (request.Scope == LedgerDocumentScope.ReceiptsOnly)
        {
            baseQuery = baseQuery.Where(e => !e.IsOfficial);
        }

        decimal openingBalance = 0m;
        if (request.From is { } fromDate)
        {
            var fromUtc = TurkeyTime.StartOfDayUtc(fromDate);
            var priorTotals = await baseQuery
                .Where(e => e.EntryDate < fromUtc)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Debit = g.Where(e => e.Direction == LedgerDirection.Debit).Sum(e => e.Amount),
                    Credit = g.Where(e => e.Direction == LedgerDirection.Credit).Sum(e => e.Amount)
                })
                .FirstOrDefaultAsync(cancellationToken);

            openingBalance = priorTotals is null ? 0m : MoneyAmount.Round2(priorTotals.Debit - priorTotals.Credit);
            baseQuery = baseQuery.Where(e => e.EntryDate >= fromUtc);
        }

        if (request.To is { } toDate)
        {
            var toExclusiveUtc = TurkeyTime.StartOfDayUtc(toDate.AddDays(1));
            baseQuery = baseQuery.Where(e => e.EntryDate < toExclusiveUtc);
        }

        var entries = await baseQuery
            .OrderBy(e => e.EntryDate)
            .ThenBy(e => e.CreatedAtUtc)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        var running = openingBalance;
        decimal totalDebit = 0m;
        decimal totalCredit = 0m;
        var dtoList = new List<CustomerStatementEntryDto>(entries.Count);

        foreach (var e in entries)
        {
            var debit = e.Direction == LedgerDirection.Debit ? e.Amount : 0m;
            var credit = e.Direction == LedgerDirection.Credit ? e.Amount : 0m;
            totalDebit = MoneyAmount.Round2(totalDebit + debit);
            totalCredit = MoneyAmount.Round2(totalCredit + credit);
            running = MoneyAmount.Round2(running + debit - credit);

            dtoList.Add(new CustomerStatementEntryDto(
                e.Id,
                e.EntryDate,
                e.Direction,
                debit,
                credit,
                running,
                e.ExchangeRate,
                e.TryAmount,
                e.SourceType,
                e.SourceId,
                e.ReversalOfId,
                e.DocumentNumber,
                e.Description,
                e.IsOfficial));
        }

        return new CustomerStatementDto(
            request.CustomerId,
            currency,
            request.From,
            request.To,
            openingBalance,
            totalDebit,
            totalCredit,
            running,
            dtoList);
    }
}
