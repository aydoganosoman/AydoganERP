using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Services;

/// <summary>Every tenant has one TenantAdmin role holding every permission.</summary>
public static class TenantAdminRole
{
    public const string Name = "TenantAdmin";

    /// <summary>Finds the role, or adds it to the context unsaved.</summary>
    public static async Task<Role> EnsureAsync(IdentityDbContext db, Guid tenantId, CancellationToken cancellationToken)
    {
        var role = db.Roles.Local.FirstOrDefault(r => r.Name == Name && r.TenantId == tenantId)
            ?? await db.Roles.FirstOrDefaultAsync(r => r.Name == Name && r.TenantId == tenantId, cancellationToken);
        if (role != null)
        {
            return role;
        }

        role = new Role(Guid.NewGuid(), Name, tenantId);
        db.Roles.Add(role);

        var permissionCodes = await db.Permissions.Select(p => p.Code).ToListAsync(cancellationToken);
        db.RolePermissions.AddRange(permissionCodes.Select(code => new RolePermission(role.Id, code)));
        return role;
    }
}
