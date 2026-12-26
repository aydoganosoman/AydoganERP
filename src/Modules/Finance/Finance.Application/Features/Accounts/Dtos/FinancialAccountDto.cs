using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Accounts.Dtos;

public sealed record FinancialAccountDto(
    Guid Id,
    string Name,
    string? Code,
    FinancialAccountType AccountType,
    string Currency,
    decimal OpeningBalance,
    decimal CurrentBalance,
    bool IsActive,
    string? Description,
    Guid? CompanyBankAccountId,
    string? BankCode,
    string? AcquirerId,
    int? TerminalSlotIndex,
    Guid? SettlementAccountId,
    decimal? CommissionRate,
    int? SettlementDays,
    DateTime CreatedAtUtc,
    Guid? BranchId = null)
{
    public static FinancialAccountDto From(FinancialAccount a) =>
        new(
            a.Id,
            a.Name,
            a.Code,
            a.AccountType,
            a.Currency,
            a.OpeningBalance,
            a.CurrentBalance,
            a.IsActive,
            a.Description,
            a.CompanyBankAccountId,
            a.BankCode,
            a.AcquirerId,
            a.TerminalSlotIndex,
            a.SettlementAccountId,
            a.CommissionRate,
            a.SettlementDays,
            a.CreatedAtUtc,
            a.BranchId);
}
