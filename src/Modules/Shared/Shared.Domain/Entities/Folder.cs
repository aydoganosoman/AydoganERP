using BuildingBlocks.Domain.Interfaces;

namespace Shared.Domain.Entities;

public class Folder : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public Guid? ParentId { get; private set; }

    private Folder() { }

    public Folder(Guid id, string name, Guid? parentId = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Id = id;
        Name = name.Trim();
        ParentId = parentId;
    }

    public void Update(string name, Guid? parentId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
        ParentId = parentId;
    }
}
