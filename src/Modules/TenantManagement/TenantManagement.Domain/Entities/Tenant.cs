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

    /// <summary>How many users a plan allows; null means no limit.</summary>
    public static int? UserLimit(string plan) => plan switch
    {
        Basic => 5,
        Standard => 25,
        _ => null
    };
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

    /// <summary>Set by hand to replace the plan's user limit: null follows the plan, 0 means no limit.</summary>
    public int? UserLimitOverride { get; private set; }

    /// <summary>The number of users this tenant may have; null means no limit.</summary>
    public int? UserLimit => UserLimitOverride switch
    {
        null => TenantPlans.UserLimit(Plan),
        0 => null,
        var limit => limit
    };

    public void SetUserLimitOverride(int? limit)
    {
        if (limit < 0) throw new ArgumentOutOfRangeException(nameof(limit), "User limit cannot be negative.");
        UserLimitOverride = limit;
    }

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
