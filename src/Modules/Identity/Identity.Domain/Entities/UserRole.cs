using System;

namespace Identity.Domain.Entities;

public class UserRole
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public Guid TenantId { get; private set; } // The tenant context for this role assignment

    // Navigation properties
    public User User { get; private set; } = null!;
    public Role Role { get; private set; } = null!;
    public Tenant Tenant { get; private set; } = null!;

    // EF Core Constructor
    private UserRole() { }

    public UserRole(Guid userId, Guid roleId, Guid tenantId)
    {
        UserId = userId;
        RoleId = roleId;
        TenantId = tenantId;
    }
}
