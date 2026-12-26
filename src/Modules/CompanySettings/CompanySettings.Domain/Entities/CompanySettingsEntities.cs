using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Domain.Entities;

public class CompanyBankAccount : IOptionalBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public string BankName { get; private set; } = null!;
    public string? BranchName { get; private set; }
    public string? AccountNo { get; private set; }
    public string? AccountName { get; private set; }
    public string Iban { get; private set; } = null!;
    public string? SwiftCode { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public bool IsActive { get; private set; }

    private CompanyBankAccount() { }

    public CompanyBankAccount(Guid id)
    {
        Id = id;
        IsActive = true;
    }

    public void Update(string bankName, string iban, string currency, string? branchName, string? accountNo,
        string? accountName, string? swiftCode, bool isActive)
    {
        BankName = bankName.Trim();
        Iban = iban;
        Currency = CurrencyCodes.Normalize(currency);
        BranchName = branchName?.Trim();
        AccountNo = accountNo?.Trim();
        AccountName = accountName?.Trim();
        SwiftCode = swiftCode?.Trim().ToUpperInvariant();
        IsActive = isActive;
    }
}

public class DocumentSeries : IOptionalBranchEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; set; }
    public DocumentType DocumentType { get; private set; }
    public string Prefix { get; private set; } = null!;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; }

    private DocumentSeries() { }

    public DocumentSeries(Guid id, DocumentType documentType, string prefix)
    {
        Id = id;
        DocumentType = documentType;
        Prefix = NormalizePrefix(prefix);
        IsActive = true;
    }

    public static string NormalizePrefix(string prefix) => prefix.Trim().ToUpperInvariant();

    public void ChangePrefix(string prefix) => Prefix = NormalizePrefix(prefix);

    public void SetFlags(bool isDefault, bool isActive)
    {
        IsDefault = isDefault;
        IsActive = isActive;
    }

    public void UnsetDefault() => IsDefault = false;
}

/// <summary>The last number issued by a series in one year. Rows are written only by the allocator.</summary>
public class DocumentSeriesCounter : ICompanyEntity
{
    public Guid SeriesId { get; private set; }
    public int Year { get; private set; }
    public long LastNumber { get; private set; }

    /// <summary>Where the year's numbering begins; nothing has been issued while the last number is below it.</summary>
    public long StartNumber { get; private set; } = 1;
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }

    private DocumentSeriesCounter() { }
}
