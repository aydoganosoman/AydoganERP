using System;

namespace Identity.Domain.Entities;

public class Tenant
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Subdomain { get; private set; } = null!;
    public string? CustomDomain { get; private set; }
    public bool IsActive { get; private set; }

    // EF Core Constructor
    private Tenant() { }

    public Tenant(Guid id, string name, string subdomain, string? customDomain = null, bool isActive = true)
    {
        Id = id;
        Name = name;
        Subdomain = subdomain.ToLowerInvariant();
        CustomDomain = customDomain?.ToLowerInvariant();
        IsActive = isActive;
    }
}
