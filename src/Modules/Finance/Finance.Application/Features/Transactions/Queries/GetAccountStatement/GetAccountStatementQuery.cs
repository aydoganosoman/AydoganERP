using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;

namespace Finance.Application.Features.Transactions.Queries.GetAccountStatement;

public sealed record GetAccountStatementQuery(Guid AccountId, DateOnly? From = null, DateOnly? To = null)
    : IQuery<AccountStatementDto>,
        IFinanceRequest;
