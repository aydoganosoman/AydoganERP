using BuildingBlocks.Domain.Interfaces;

namespace Shared.Domain.Entities;

public class Category : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public Guid? ParentId { get; private set; }

    private Category() { }

    public Category(Guid id, string name, string? description = null, Guid? parentId = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Id = id;
        Name = name.Trim();
        Description = description?.Trim();
        ParentId = parentId;
    }

    public void Update(string name, string? description, Guid? parentId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
        Description = description?.Trim();
        ParentId = parentId;
    }
}
