using System;

namespace Identity.Domain.Entities;

public static class TenantUserStatus
{
    public const string Active = "Active";
    public const string Suspended = "Suspended";
}

public class TenantUser
{
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public string Status { get; private set; } = null!; // Active, Invited, Suspended

    // Navigation properties
    public Tenant Tenant { get; private set; } = null!;
    public User User { get; private set; } = null!;

    // EF Core Constructor
    private TenantUser() { }

    public TenantUser(Guid tenantId, Guid userId, string status = "Active")
    {
        TenantId = tenantId;
        UserId = userId;
        Status = status;
    }

    public void UpdateStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status)) throw new ArgumentException("Status cannot be empty.", nameof(status));
        Status = status;
    }
}
