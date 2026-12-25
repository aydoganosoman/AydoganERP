using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Dtos;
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
        var balances = await _db.CustomerBalances
            .AsNoTracking()
            .Where(b => b.CustomerId == request.CustomerId)
            .OrderBy(b => b.Currency)
            .ToListAsync(cancellationToken);

        return balances.Select(CustomerBalanceDto.From).ToList();
    }
}
