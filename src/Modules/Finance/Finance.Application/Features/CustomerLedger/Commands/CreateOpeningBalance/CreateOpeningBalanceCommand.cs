using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;

public sealed record CreateOpeningBalanceCommand(
    Guid CustomerId,
    DateTime EntryDate,
    LedgerDirection Direction,
    decimal Amount,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1m,
    string? DocumentNumber = null,
    string? Description = null,
    Guid? BranchId = null) : ICommand<CustomerBalanceDto>, IFinanceRequest;
