using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transactions.Dtos;

namespace Finance.Application.Features.Transactions.Commands.CreateTransfer;

public sealed record CreateTransferCommand(
    Guid SourceAccountId,
    Guid TargetAccountId,
    DateTime TransactionDate,
    decimal SourceAmount,
    string SourceCurrency = CurrencyCodes.Default,
    decimal SourceExchangeRate = 1m,
    decimal? TargetAmount = null,
    string? TargetCurrency = null,
    decimal? TargetExchangeRate = null,
    string? DocumentNumber = null,
    string? Description = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    Guid? BranchId = null) : ICommand<FinancialTransactionDto>, IFinanceRequest;
