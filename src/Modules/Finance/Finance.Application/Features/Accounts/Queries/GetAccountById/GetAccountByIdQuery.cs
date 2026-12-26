using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;

namespace Finance.Application.Features.Accounts.Queries.GetAccountById;

public sealed record GetAccountByIdQuery(Guid Id) : IQuery<FinancialAccountDto>, IFinanceRequest;
