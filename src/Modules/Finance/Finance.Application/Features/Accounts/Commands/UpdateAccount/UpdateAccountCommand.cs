using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;

namespace Finance.Application.Features.Accounts.Commands.UpdateAccount;

public sealed record UpdateAccountCommand(
    Guid Id,
    string Name,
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
