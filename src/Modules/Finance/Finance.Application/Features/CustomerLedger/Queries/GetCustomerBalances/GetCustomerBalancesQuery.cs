using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.CustomerLedger.Dtos;

namespace Finance.Application.Features.CustomerLedger.Queries.GetCustomerBalances;

public sealed record GetCustomerBalancesQuery(Guid CustomerId, LedgerDocumentScope Scope = LedgerDocumentScope.All)
    : IQuery<IReadOnlyList<CustomerBalanceDto>>,
        IFinanceRequest;
