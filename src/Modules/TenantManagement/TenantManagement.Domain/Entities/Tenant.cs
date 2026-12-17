using System;
using System.Collections.Generic;

namespace TenantManagement.Domain.Entities;

/// <summary>The plans a tenant can be on.</summary>
public static class TenantPlans
{
    public const string Basic = "Basic";
    public const string Standard = "Standard";
    public const string Enterprise = "Enterprise";

    public static readonly IReadOnlyList<string> All = [Basic, Standard, Enterprise];
}

public class Tenant
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Subdomain { get; private set; } = null!;
    public string? CustomDomain { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string Plan { get; private set; } = null!; // e.g. "Basic", "Standard", "Enterprise"

    // EF Core Constructor
    private Tenant() { }

    public Tenant(Guid id, string name, string subdomain, string? customDomain, string plan)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tenant name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(subdomain)) throw new ArgumentException("Subdomain cannot be empty.", nameof(subdomain));

        Id = id;
        Name = name;
        Subdomain = subdomain.ToLowerInvariant();
        CustomDomain = customDomain?.ToLowerInvariant();
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        Plan = plan;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
    public void UpdatePlan(string newPlan)
    {
        if (string.IsNullOrWhiteSpace(newPlan)) throw new ArgumentException("Plan cannot be empty.", nameof(newPlan));
        Plan = newPlan;
    }
}
