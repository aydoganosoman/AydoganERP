using BuildingBlocks.Domain.Interfaces;
using Shared.Domain.Enums;

namespace Shared.Domain.Entities;

public class TagGroup : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    /// <summary>Where the group's tags are offered; None for everywhere.</summary>
    public UsageArea UsageArea { get; private set; }
    public bool IsActive { get; private set; } = true;
    public List<Tag> Tags { get; private set; } = new();

    private TagGroup() { }

    public TagGroup(Guid id, string name, UsageArea usageArea = UsageArea.None, bool isActive = true)
    {
        Id = id;
        Update(name, usageArea, isActive);
    }

    public void Update(string name, UsageArea usageArea = UsageArea.None, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (!UsageAreas.IsValid(usageArea)) throw new ArgumentException("Unknown usage area.", nameof(usageArea));
        Name = name.Trim();
        UsageArea = usageArea;
        IsActive = isActive;
    }
}
