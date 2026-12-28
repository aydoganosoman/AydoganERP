using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Accounts.Commands.CreateAccount;

public sealed record CreateAccountCommand(
    string Name,
    FinancialAccountType AccountType,
    string Currency = CurrencyCodes.Default,
    decimal OpeningBalance = 0m,
    string? Code = null,
    string? Description = null,
    Guid? CompanyBankAccountId = null,
    string? BankCode = null,
    string? AcquirerId = null,
    int? TerminalSlotIndex = null,
    Guid? SettlementAccountId = null,
    decimal? CommissionRate = null,
    int? SettlementDays = null,
    Guid? BranchId = null,
    Guid? BankProfileId = null) : ICommand<FinancialAccountDto>, IFinanceRequest;
