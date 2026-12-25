using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transactions.Dtos;

public sealed record AccountStatementEntryDto(
    Guid Id,
    Guid TransactionId,
    DateTime MovementDate,
    AccountMovementDirection Direction,
    decimal AmountIn,
    decimal AmountOut,
    decimal RunningBalance,
    decimal ExchangeRate,
    decimal TryAmount,
    Guid? ReversalOfMovementId,
    string? DocumentNumber,
    string? Description);

public sealed record AccountStatementDto(
    Guid AccountId,
    string AccountName,
    string Currency,
    DateOnly? From,
    DateOnly? To,
    decimal OpeningBalance,
    decimal TotalIn,
    decimal TotalOut,
    decimal ClosingBalance,
    IReadOnlyList<AccountStatementEntryDto> Entries);
