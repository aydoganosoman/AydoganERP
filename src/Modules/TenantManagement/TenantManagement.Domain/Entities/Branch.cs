using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Domain.Entities;

/// <summary>Editable metadata of a branch card; the code is fixed at creation.</summary>
public sealed record BranchData(
    string Name,
    BranchType Type = BranchType.Branch,
    Guid? CityId = null,
    Guid? DistrictId = null,
    string? AddressLine = null,
    string? Phone = null,
    string? Email = null,
    string? ManagerName = null,
    Guid? DefaultCashAccountId = null);

/// <summary>A branch / workplace belonging to one company inside a tenant.</summary>
public partial class Branch
{
    public const string DefaultCode = "MERKEZ";
    public const string DefaultName = "Merkez Şube";

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public BranchType Type { get; private set; }
    public BranchStatus Status { get; private set; }
    public bool IsDefault { get; private set; }
    public Guid? CityId { get; private set; }
    public Guid? DistrictId { get; private set; }
    public string? AddressLine { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? ManagerName { get; private set; }
    /// <summary>Optional default cash account id in Finance paired with this branch (loose cross-module reference).</summary>
    public Guid? DefaultCashAccountId { get; private set; }
    /// <summary>Monotonically incremented on every state change so downstream snapshots ignore stale events.</summary>
    public long Version { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public bool IsActive => Status == BranchStatus.Active;

    private Branch() { }

    public static Branch Create(Guid id, Guid tenantId, Guid companyId, string code, BranchData data, bool isDefault = false)
    {
        Guard.Against(tenantId == Guid.Empty, "Kiracı bilgisi zorunludur.");
        Guard.Against(companyId == Guid.Empty, "Firma bilgisi zorunludur.");

        var now = DateTime.UtcNow;
        var branch = new Branch
        {
            Id = id,
            TenantId = tenantId,
            CompanyId = companyId,
            Code = NormalizeCode(code),
            Status = BranchStatus.Active,
            IsDefault = isDefault,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };
        branch.Apply(data);
        return branch;
    }

    public static Branch CreateDefault(Guid id, Guid tenantId, Guid companyId) =>
        Create(id, tenantId, companyId, DefaultCode, new BranchData(DefaultName, BranchType.Headquarters), isDefault: true);

    public static string NormalizeCode(string code)
    {
        Guard.Against(string.IsNullOrWhiteSpace(code), "Şube kodu boş olamaz.");
        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(!CodePattern().IsMatch(normalized),
            "Şube kodu 1-20 karakter olmalı ve yalnızca harf, rakam, '-' veya '_' içerebilir.");
        return normalized;
    }

    public void Update(BranchData data)
    {
        Apply(data);
        Touch();
    }

    public void SetDefault(bool isDefault)
    {
        Guard.Against(isDefault && Status != BranchStatus.Active, "Pasif şube varsayılan yapılamaz.");
        IsDefault = isDefault;
        Touch();
    }

    public void Activate()
    {
        Status = BranchStatus.Active;
        Touch();
    }

    public void Deactivate()
    {
        Guard.Against(IsDefault, "Varsayılan şube pasife alınamaz; önce başka bir şubeyi varsayılan yapın.");
        Status = BranchStatus.Passive;
        Touch();
    }

    private void Apply(BranchData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Name), "Şube adı boş olamaz.");
        Guard.Against(data.Name.Trim().Length > 150, "Şube adı en fazla 150 karakter olabilir.");
        Guard.Against(!Enum.IsDefined(data.Type), "Şube türü geçersiz.");

        Name = data.Name.Trim();
        Type = data.Type;
        CityId = data.CityId;
        DistrictId = data.DistrictId;
        AddressLine = Clean(data.AddressLine, 500);
        Phone = Clean(data.Phone, 30);
        Email = Clean(data.Email, 150);
        ManagerName = Clean(data.ManagerName, 150);
        DefaultCashAccountId = data.DefaultCashAccountId;
    }

    private void Touch()
    {
        Version++;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? Clean(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    [GeneratedRegex("^[A-Z0-9\\-_]{1,20}$")]
    private static partial Regex CodePattern();
}
