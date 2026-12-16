using BuildingBlocks.Domain.Interfaces;

namespace Shared.Domain.Entities;

public class Group : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }

    private Group() { }

    public Group(Guid id, string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Id = id;
        Name = name.Trim();
        Description = description?.Trim();
    }

    public void Update(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
        Description = description?.Trim();
    }
}
