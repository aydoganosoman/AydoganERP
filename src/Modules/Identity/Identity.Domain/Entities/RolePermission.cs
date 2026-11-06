using System;

namespace Identity.Domain.Entities;

public class RolePermission
{
    public Guid RoleId { get; private set; }
    public string PermissionCode { get; private set; } = null!;

    // Navigation properties
    public Role Role { get; private set; } = null!;
    public Permission Permission { get; private set; } = null!;

    // EF Core Constructor
    private RolePermission() { }

    public RolePermission(Guid roleId, string permissionCode)
    {
        RoleId = roleId;
        PermissionCode = permissionCode.ToLowerInvariant().Trim();
    }
}
