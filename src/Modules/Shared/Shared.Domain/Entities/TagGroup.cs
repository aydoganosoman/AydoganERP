using BuildingBlocks.Domain.Interfaces;

namespace Shared.Domain.Entities;

public class TagGroup : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public List<Tag> Tags { get; private set; } = new();

    private TagGroup() { }

    public TagGroup(Guid id, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Id = id;
        Name = name.Trim();
    }

    public void Update(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
    }
}
