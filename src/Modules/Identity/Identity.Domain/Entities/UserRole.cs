using System;

namespace Identity.Domain.Entities;

public class UserRole
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public Guid TenantId { get; private set; } // The tenant context for this role assignment

    /// <summary>The company this role applies to; null means every company in the tenant.</summary>
    public Guid? CompanyId { get; private set; }

    /// <summary>The branch this role applies to; null means every branch in the company.</summary>
    public Guid? BranchId { get; private set; }

    // Navigation properties
    public User User { get; private set; } = null!;
    public Role Role { get; private set; } = null!;
    public Tenant Tenant { get; private set; } = null!;

    // EF Core Constructor
    private UserRole() { }

    public UserRole(Guid userId, Guid roleId, Guid tenantId, Guid? companyId = null, Guid? branchId = null)
    {
        if (branchId.HasValue && !companyId.HasValue)
        {
            throw new ArgumentException("A branch-scoped role assignment must specify a company.", nameof(branchId));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        RoleId = roleId;
        TenantId = tenantId;
        CompanyId = companyId;
        BranchId = branchId;
    }
}
