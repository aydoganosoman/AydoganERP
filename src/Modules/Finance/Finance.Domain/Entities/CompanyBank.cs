using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>
/// A company's primary bank relationship card (e.g. Akbank, Ziraat Bankası) grouping sub-accounts,
/// POS terminals, corporate credit cards, and check/note accounts.
/// </summary>
public class CompanyBank : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string BankCode { get; private set; } = null!;
    public string BankName { get; private set; } = null!;
    public string? BranchName { get; private set; }
    public string? BranchCode { get; private set; }
    public string? OfficerName { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public decimal CreditLimit { get; private set; }
    public decimal PosLimit { get; private set; }
    public string? Notes { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private CompanyBank() { }

    public static CompanyBank Create(
        string bankCode,
        string bankName,
        string? branchName = null,
        string? branchCode = null,
        string? officerName = null,
        string? phone = null,
        string? email = null,
        decimal creditLimit = 0m,
        decimal posLimit = 0m,
        string? notes = null,
        bool isActive = true)
    {
        var now = DateTime.UtcNow;
        var bank = new CompanyBank
        {
            Id = Guid.NewGuid(),
            BankCode = NormalizeCode(bankCode),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        bank.Apply(bankName, branchName, branchCode, officerName, phone, email, creditLimit, posLimit, notes, isActive);
        return bank;
    }

    public void Update(
        string bankName,
        string? branchName = null,
        string? branchCode = null,
        string? officerName = null,
        string? phone = null,
        string? email = null,
        decimal creditLimit = 0m,
        decimal posLimit = 0m,
        string? notes = null,
        bool isActive = true)
    {
        Apply(bankName, branchName, branchCode, officerName, phone, email, creditLimit, posLimit, notes, isActive);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public static string NormalizeCode(string bankCode)
    {
        Guard.Against(string.IsNullOrWhiteSpace(bankCode), "Banka kodu boş olamaz.");
        var normalized = bankCode.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > 10, "Banka kodu en fazla 10 karakter olabilir.");
        return normalized;
    }

    private void Apply(
        string bankName,
        string? branchName,
        string? branchCode,
        string? officerName,
        string? phone,
        string? email,
        decimal creditLimit,
        decimal posLimit,
        string? notes,
        bool isActive)
    {
        Guard.Against(string.IsNullOrWhiteSpace(bankName), "Banka adı boş olamaz.");
        Guard.Against(creditLimit < 0m, "Kredi limiti negatif olamaz.");
        Guard.Against(posLimit < 0m, "POS limiti negatif olamaz.");

        BankName = bankName.Trim();
        BranchName = Clean(branchName);
        BranchCode = CleanUpper(branchCode);
        OfficerName = Clean(officerName);
        Phone = Clean(phone);
        Email = Clean(email);
        CreditLimit = Math.Round(creditLimit, 2, MidpointRounding.AwayFromZero);
        PosLimit = Math.Round(posLimit, 2, MidpointRounding.AwayFromZero);
        Notes = Clean(notes);
        IsActive = isActive;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? CleanUpper(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
