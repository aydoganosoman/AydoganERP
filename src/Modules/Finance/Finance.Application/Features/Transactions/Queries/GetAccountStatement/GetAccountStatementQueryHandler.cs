using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transactions.Queries.GetAccountStatement;

public sealed class GetAccountStatementQueryHandler : IQueryHandler<GetAccountStatementQuery, AccountStatementDto>
{
    private readonly IFinanceDbContext _db;

    public GetAccountStatementQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<AccountStatementDto> Handle(GetAccountStatementQuery request, CancellationToken cancellationToken)
    {
        var account = await _db.FinancialAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.AccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.AccountId);

        var baseQuery = _db.AccountMovements
            .AsNoTracking()
            .Where(m => m.AccountId == request.AccountId);

        var openingBalance = account.OpeningBalance;
        if (request.From is { } fromDate)
        {
            var fromUtc = TurkeyTime.StartOfDayUtc(fromDate);
            var priorTotals = await baseQuery
                .Where(m => m.MovementDate < fromUtc)
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    In = g.Where(m => m.Direction == AccountMovementDirection.In).Sum(m => m.Amount),
                    Out = g.Where(m => m.Direction == AccountMovementDirection.Out).Sum(m => m.Amount)
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (priorTotals is not null)
            {
                openingBalance = MoneyAmount.Round2(openingBalance + priorTotals.In - priorTotals.Out);
            }

            baseQuery = baseQuery.Where(m => m.MovementDate >= fromUtc);
        }

        if (request.To is { } toDate)
        {
            var toExclusiveUtc = TurkeyTime.StartOfDayUtc(toDate.AddDays(1));
            baseQuery = baseQuery.Where(m => m.MovementDate < toExclusiveUtc);
        }

        var movements = await baseQuery
            .OrderBy(m => m.MovementDate)
            .ThenBy(m => m.CreatedAtUtc)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var running = openingBalance;
        decimal totalIn = 0m;
        decimal totalOut = 0m;
        var entries = new List<AccountStatementEntryDto>(movements.Count);

        foreach (var m in movements)
        {
            var amountIn = m.Direction == AccountMovementDirection.In ? m.Amount : 0m;
            var amountOut = m.Direction == AccountMovementDirection.Out ? m.Amount : 0m;
            totalIn = MoneyAmount.Round2(totalIn + amountIn);
            totalOut = MoneyAmount.Round2(totalOut + amountOut);
            running = MoneyAmount.Round2(running + amountIn - amountOut);

            entries.Add(new AccountStatementEntryDto(
                m.Id,
                m.TransactionId,
                m.MovementDate,
                m.Direction,
                amountIn,
                amountOut,
                running,
                m.ExchangeRate,
                m.TryAmount,
                m.ReversalOfMovementId,
                m.DocumentNumber,
                m.Description));
        }

        return new AccountStatementDto(
            account.Id,
            account.Name,
            account.Currency,
            request.From,
            request.To,
            openingBalance,
            totalIn,
            totalOut,
            running,
            entries);
    }
}
