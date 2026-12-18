using BuildingBlocks.Domain.Interfaces;

namespace Shared.Domain.Entities;

public class Folder : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public Guid? ParentId { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Folder() { }

    public Folder(Guid id, string name, Guid? parentId = null, bool isActive = true)
    {
        Id = id;
        Update(name, parentId, isActive);
    }

    public void Update(string name, Guid? parentId, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (parentId.HasValue && parentId == Id) throw new ArgumentException("A folder cannot be its own parent.", nameof(parentId));
        Name = name.Trim();
        ParentId = parentId;
        IsActive = isActive;
    }
}
