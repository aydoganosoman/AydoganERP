using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transactions.Commands.CreateCollection;

public sealed record CreateCollectionCommand(
    Guid AccountId,
    Guid CustomerId,
    DateTime TransactionDate,
    PaymentChannel PaymentChannel,
    decimal Amount,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1m,
    string? DocumentNumber = null,
    string? Description = null,
    PosMetadata? Pos = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    IReadOnlyList<AllocationItem>? Allocations = null,
    Guid? BranchId = null) : ICommand<FinancialTransactionDto>, IFinanceRequest;
