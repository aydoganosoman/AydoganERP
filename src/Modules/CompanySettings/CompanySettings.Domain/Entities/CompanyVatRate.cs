using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace CompanySettings.Domain.Entities;

/// <summary>Tenant/company-owned VAT rate definition, seeded with standard Turkish rates on provisioning.</summary>
public class CompanyVatRate : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public decimal Rate { get; private set; }
    public int? OkcDepartmentNo { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; }
    public int SortOrder { get; private set; }

    private CompanyVatRate() { }

    public CompanyVatRate(
        Guid id,
        string code,
        string name,
        decimal rate,
        int? okcDepartmentNo = null,
        bool isDefault = false,
        bool isActive = true,
        int sortOrder = 0)
    {
        Id = id;
        Code = NormalizeCode(code);
        Apply(name, rate, okcDepartmentNo, isDefault, isActive, sortOrder);
    }

    public static string NormalizeCode(string code)
    {
        Guard.Against(string.IsNullOrWhiteSpace(code), "KDV kodu boş olamaz.");
        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > 20, "KDV kodu en fazla 20 karakter olabilir.");
        return normalized;
    }

    public void Update(
        string code,
        string name,
        decimal rate,
        int? okcDepartmentNo,
        bool isDefault,
        bool isActive,
        int sortOrder)
    {
        Code = NormalizeCode(code);
        Apply(name, rate, okcDepartmentNo, isDefault, isActive, sortOrder);
    }

    public void UnsetDefault() => IsDefault = false;

    public static IReadOnlyList<CompanyVatRate> CreateDefaults() =>
    [
        new(Guid.NewGuid(), "KDV0", "%0 KDV", 0m, okcDepartmentNo: 1, isDefault: false, isActive: true, sortOrder: 1),
        new(Guid.NewGuid(), "KDV1", "%1 KDV", 1m, okcDepartmentNo: 2, isDefault: false, isActive: true, sortOrder: 2),
        new(Guid.NewGuid(), "KDV10", "%10 KDV", 10m, okcDepartmentNo: 3, isDefault: false, isActive: true, sortOrder: 3),
        new(Guid.NewGuid(), "KDV20", "%20 KDV", 20m, okcDepartmentNo: 4, isDefault: true, isActive: true, sortOrder: 4)
    ];

    private void Apply(string name, decimal rate, int? okcDepartmentNo, bool isDefault, bool isActive, int sortOrder)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), "KDV adı boş olamaz.");
        var cleanName = name.Trim();
        Guard.Against(cleanName.Length > 100, "KDV adı en fazla 100 karakter olabilir.");
        Guard.Against(rate is < 0m or > 100m, "KDV oranı 0 ile 100 arasında olmalıdır.");
        Guard.Against(okcDepartmentNo is < 1 or > 99, "ÖKC departman no 1 ile 99 arasında olmalıdır.");
        Guard.Against(isDefault && !isActive, "Pasif bir KDV oranı varsayılan yapılamaz.");

        Name = cleanName;
        Rate = Math.Round(rate, 2, MidpointRounding.AwayFromZero);
        OkcDepartmentNo = okcDepartmentNo;
        IsDefault = isDefault;
        IsActive = isActive;
        SortOrder = sortOrder;
    }
}
