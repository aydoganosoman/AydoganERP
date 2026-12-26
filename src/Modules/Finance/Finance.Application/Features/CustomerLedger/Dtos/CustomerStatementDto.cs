using BuildingBlocks.Application.OpenApi;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CustomerLedger.Dtos;

public sealed record CustomerStatementEntryDto(
    Guid Id,
    DateTime EntryDate,
    LedgerDirection Direction,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance,
    decimal ExchangeRate,
    decimal TryAmount,
    LedgerSourceType SourceType,
    Guid? SourceId,
    Guid? ReversalOfId,
    string? DocumentNumber,
    string? Description,
    [property: ApiField(Filterable = true)] bool IsOfficial = true);

public sealed record CustomerStatementDto(
    Guid CustomerId,
    string Currency,
    DateOnly? From,
    DateOnly? To,
    decimal OpeningBalance,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal ClosingBalance,
    IReadOnlyList<CustomerStatementEntryDto> Entries);
