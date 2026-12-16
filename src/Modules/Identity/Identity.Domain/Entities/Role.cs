using System;

namespace Identity.Domain.Entities;

public class Role
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public Guid? TenantId { get; private set; } // Null for system defaults, Guid for custom tenant roles

    // Navigation (optional but recommended for tenant checking)
    public Tenant? Tenant { get; private set; }

    // EF Core Constructor
    private Role() { }

    public Role(Guid id, string name, Guid? tenantId = null)
    {
        Id = id;
        TenantId = tenantId;
        Rename(name);
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Role name cannot be empty.", nameof(name));
        Name = name.Trim();
    }
}
