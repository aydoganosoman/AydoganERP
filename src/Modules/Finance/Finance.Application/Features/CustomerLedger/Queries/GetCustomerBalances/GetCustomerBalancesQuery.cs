using BuildingBlocks.Application.Messaging;
using Finance.Application.Features.CustomerLedger.Dtos;

namespace Finance.Application.Features.CustomerLedger.Queries.GetCustomerBalances;

public sealed record GetCustomerBalancesQuery(Guid CustomerId) : IQuery<IReadOnlyList<CustomerBalanceDto>>;
