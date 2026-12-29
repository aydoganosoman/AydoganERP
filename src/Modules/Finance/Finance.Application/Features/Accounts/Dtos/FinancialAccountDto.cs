using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using CompanySettings.Contracts;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Accounts.Dtos;

public sealed record FinancialAccountDto(
    Guid Id,
    [property: ApiField(Sortable = true)] string Name,
    string? Code,
    FinancialAccountType AccountType,
    string Currency,
    decimal OpeningBalance,
    [property: ApiField(Sortable = true)] decimal CurrentBalance,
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
    [property: ApiField(Filterable = true)] Guid? BranchId = null,
    [property: ApiField(SourceModule = "CompanySettings", Freshness = DataFreshness.Realtime)] string? CompanyBankAccountIban = null,
    [property: ApiField(SourceModule = "CompanySettings", Freshness = DataFreshness.Realtime)] string? CompanyBankAccountBranchName = null,
    [property: ApiField(Sortable = true, Filterable = true)] bool IsDefault = false,
    Guid? BankProfileId = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchCode = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchName = null,
    bool? HasMovements = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Realtime)] bool? CanDelete = null)
{
    public static FinancialAccountDto From(
        FinancialAccount a,
        CompanyBankAccountSummary? bank = null,
        string? branchCode = null,
        string? branchName = null,
        bool? hasMovements = null,
        bool? canDelete = null) =>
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
            a.BranchId,
            bank?.Iban,
            bank?.BranchName,
            a.IsDefault,
            a.BankProfileId,
            branchCode,
            branchName,
            hasMovements,
            canDelete);
}
