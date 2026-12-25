using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;

namespace Finance.Application.Features.Transactions.Commands.ReverseTransaction;

public sealed record ReverseTransactionCommand(
    Guid Id,
    DateTime? ReversalDate = null,
    string? Reason = null) : ICommand<FinancialTransactionDto>, IFinanceRequest;
