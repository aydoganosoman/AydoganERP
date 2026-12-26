using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;

namespace Finance.Application.Features.Transactions.Queries.GetTransactionById;

public sealed record GetTransactionByIdQuery(Guid Id) : IQuery<FinancialTransactionDto>, IFinanceRequest;
