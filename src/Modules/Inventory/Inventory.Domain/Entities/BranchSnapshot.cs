using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>Eventual read-model snapshot of TenantManagement branches for sorting/filtering inside Inventory.</summary>
public sealed class BranchSnapshot : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; }
    public long Version { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private BranchSnapshot() { }

    public BranchSnapshot(Guid id, Guid tenantId, Guid companyId, string code, string name, bool isDefault, bool isActive, long version, DateTime updatedAtUtc)
    {
        Id = id;
        TenantId = tenantId;
        CompanyId = companyId;
        Code = code;
        Name = name;
        IsDefault = isDefault;
        IsActive = isActive;
        Version = version;
        UpdatedAtUtc = updatedAtUtc;
    }

    public bool ApplyIfNewer(string code, string name, bool isDefault, bool isActive, long version, DateTime updatedAtUtc)
    {
        if (version < Version)
        {
            return false;
        }

        Code = code;
        Name = name;
        IsDefault = isDefault;
        IsActive = isActive;
        Version = version;
        UpdatedAtUtc = updatedAtUtc;
        return true;
    }
}
