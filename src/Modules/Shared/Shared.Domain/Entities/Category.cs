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

    /// <summary>The group whose usage area decides where the category is offered; offered everywhere when null.</summary>
    public Guid? GroupId { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Category() { }

    public Category(Guid id, string name, string? description = null, Guid? parentId = null, Guid? groupId = null,
        bool isActive = true)
    {
        Id = id;
        Update(name, description, parentId, groupId, isActive);
    }

    public void Update(string name, string? description, Guid? parentId, Guid? groupId = null, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (parentId.HasValue && parentId == Id) throw new ArgumentException("A category cannot be its own parent.", nameof(parentId));
        Name = name.Trim();
        Description = description?.Trim();
        ParentId = parentId;
        GroupId = groupId;
        IsActive = isActive;
    }
}
