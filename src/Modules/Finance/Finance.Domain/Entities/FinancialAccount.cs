using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>
/// A company's cash box, bank account, POS terminal, corporate credit card, or meal card settlement account.
/// Currency, account type, and opening balance are fixed at creation to preserve ledger integrity.
/// </summary>
public class FinancialAccount : IOptionalBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public string Name { get; private set; } = null!;
    public string? Code { get; private set; }
    public FinancialAccountType AccountType { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public decimal OpeningBalance { get; private set; }
    public decimal CurrentBalance { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    // Optional links & standard Turkish bank / BKM / YN ÖKC (GMP-3) identifiers.
    public Guid? BankProfileId { get; private set; }
    public Guid? CompanyBankAccountId { get; private set; }
    public string? BankCode { get; private set; }
    public string? AcquirerId { get; private set; }
    public int? TerminalSlotIndex { get; private set; }
    public Guid? SettlementAccountId { get; private set; }
    public decimal? CommissionRate { get; private set; }
    public int? SettlementDays { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private FinancialAccount() { }

    public static FinancialAccount Create(
        string name,
        FinancialAccountType accountType,
        string currency,
        decimal openingBalance = 0m,
        string? code = null,
        string? description = null,
        Guid? companyBankAccountId = null,
        string? bankCode = null,
        string? acquirerId = null,
        int? terminalSlotIndex = null,
        Guid? settlementAccountId = null,
        decimal? commissionRate = null,
        int? settlementDays = null,
        Guid? bankProfileId = null)
    {
        Guard.Against(!Enum.IsDefined(accountType), "Bilinmeyen hesap türü.");
        var normalizedCurrency = CurrencyCodes.Normalize(currency);
        var roundedOpening = MoneyAmount.Round2(openingBalance);

        var account = new FinancialAccount
        {
            Id = Guid.NewGuid(),
            AccountType = accountType,
            Currency = normalizedCurrency,
            OpeningBalance = roundedOpening,
            CurrentBalance = roundedOpening,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        account.ApplyMetadata(
            name,
            code,
            description,
            companyBankAccountId,
            bankCode,
            acquirerId,
            terminalSlotIndex,
            settlementAccountId,
            commissionRate,
            settlementDays,
            bankProfileId);

        return account;
    }

    public void Update(
        string name,
        string? code = null,
        string? description = null,
        Guid? companyBankAccountId = null,
        string? bankCode = null,
        string? acquirerId = null,
        int? terminalSlotIndex = null,
        Guid? settlementAccountId = null,
        decimal? commissionRate = null,
        int? settlementDays = null,
        Guid? bankProfileId = null) =>
        ApplyMetadata(
            name,
            code,
            description,
            companyBankAccountId,
            bankCode,
            acquirerId,
            terminalSlotIndex,
            settlementAccountId,
            commissionRate,
            settlementDays,
            bankProfileId);

    public void SetActive(bool isActive) => IsActive = isActive;

    public void SetDefault(bool isDefault)
    {
        Guard.Against(isDefault && !IsActive, "Pasif hesap varsayılan yapılamaz.");
        IsDefault = isDefault;
    }

    public void ApplyBalanceDelta(decimal delta) =>
        CurrentBalance = MoneyAmount.Round2(CurrentBalance + delta);

    private void ApplyMetadata(
        string name,
        string? code,
        string? description,
        Guid? companyBankAccountId,
        string? bankCode,
        string? acquirerId,
        int? terminalSlotIndex,
        Guid? settlementAccountId,
        decimal? commissionRate,
        int? settlementDays,
        Guid? bankProfileId)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), "Hesap adı boş olamaz.");
        Guard.Against(terminalSlotIndex is < 1, "Terminal slot (MX) değeri en az 1 olmalı.");
        Guard.Against(settlementAccountId.HasValue && settlementAccountId.Value == Id, "POS takas hesabı kendisi olamaz.");
        Guard.Against(commissionRate is < 0 or > 100, "Komisyon oranı 0 ile 100 arasında olmalı.");
        Guard.Against(settlementDays is < 0 or > 365, "Valör gün sayısı 0 ile 365 arasında olmalı.");

        Name = name.Trim();
        Code = CleanUpper(code);
        Description = Clean(description);
        BankProfileId = bankProfileId;
        CompanyBankAccountId = companyBankAccountId;
        BankCode = CleanUpper(bankCode);
        AcquirerId = CleanUpper(acquirerId);
        TerminalSlotIndex = terminalSlotIndex;
        SettlementAccountId = settlementAccountId;
        CommissionRate = commissionRate.HasValue ? Math.Round(commissionRate.Value, 2, MidpointRounding.AwayFromZero) : null;
        SettlementDays = settlementDays;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? CleanUpper(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
