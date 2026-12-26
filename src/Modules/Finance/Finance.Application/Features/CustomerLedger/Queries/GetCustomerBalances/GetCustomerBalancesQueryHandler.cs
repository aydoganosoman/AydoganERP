using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Dtos;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CustomerLedger.Queries.GetCustomerBalances;

public sealed class GetCustomerBalancesQueryHandler : IQueryHandler<GetCustomerBalancesQuery, IReadOnlyList<CustomerBalanceDto>>
{
    private readonly IFinanceDbContext _db;

    public GetCustomerBalancesQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CustomerBalanceDto>> Handle(GetCustomerBalancesQuery request, CancellationToken cancellationToken)
    {
        if (request.Scope == LedgerDocumentScope.All)
        {
            var balances = await _db.CustomerBalances
                .AsNoTracking()
                .Where(b => b.CustomerId == request.CustomerId)
                .OrderBy(b => b.Currency)
                .ToListAsync(cancellationToken);

            return balances.Select(CustomerBalanceDto.From).ToList();
        }

        var isOfficial = request.Scope == LedgerDocumentScope.OfficialOnly;
        var grouped = await _db.CustomerLedgerEntries
            .AsNoTracking()
            .Where(e => e.CustomerId == request.CustomerId && e.IsOfficial == isOfficial)
            .GroupBy(e => e.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                DebitTotal = g.Where(e => e.Direction == LedgerDirection.Debit).Sum(e => e.Amount),
                CreditTotal = g.Where(e => e.Direction == LedgerDirection.Credit).Sum(e => e.Amount),
                UpdatedAtUtc = g.Max(e => e.CreatedAtUtc)
            })
            .OrderBy(x => x.Currency)
            .ToListAsync(cancellationToken);

        return grouped
            .Select(x => new CustomerBalanceDto(
                request.CustomerId,
                x.Currency,
                MoneyAmount.Round2(x.DebitTotal),
                MoneyAmount.Round2(x.CreditTotal),
                MoneyAmount.Round2(x.DebitTotal - x.CreditTotal),
                x.UpdatedAtUtc))
            .ToList();
    }
}
