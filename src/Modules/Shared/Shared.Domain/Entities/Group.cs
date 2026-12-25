using BuildingBlocks.Domain.Interfaces;
using Shared.Domain.Enums;

namespace Shared.Domain.Entities;

public class Group : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }

    /// <summary>Where the group's categories are offered; None for everywhere.</summary>
    public UsageArea UsageArea { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Group() { }

    public Group(Guid id, string name, string? description = null, UsageArea usageArea = UsageArea.None, bool isActive = true)
    {
        Id = id;
        Update(name, description, usageArea, isActive);
    }

    public void Update(string name, string? description, UsageArea usageArea = UsageArea.None, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (!UsageAreas.IsValid(usageArea)) throw new ArgumentException("Unknown usage area.", nameof(usageArea));
        Name = name.Trim();
        Description = description?.Trim();
        UsageArea = usageArea;
        IsActive = isActive;
    }
}
