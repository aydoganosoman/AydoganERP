using BuildingBlocks.Domain.Interfaces;

namespace Shared.Domain.Entities;

public class Tag : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public string? Color { get; private set; }
    public Guid TagGroupId { get; private set; }

    private Tag() { }

    public Tag(Guid id, string name, Guid tagGroupId, string? color = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Id = id;
        Name = name.Trim();
        TagGroupId = tagGroupId;
        Color = color?.Trim();
    }

    public void Update(string name, string? color)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
        Color = color?.Trim();
    }
}
