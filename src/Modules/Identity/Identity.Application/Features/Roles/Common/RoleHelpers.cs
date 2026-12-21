using BuildingBlocks.Application.Common.Exceptions;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Roles.Common;

internal static class RoleHelpers
{
    public static async Task<List<string>> ResolvePermissionsAsync(
        this IIdentityDbContext db,
        AccessGuard guard,
        IReadOnlyList<string> requested,
        CancellationToken cancellationToken)
    {
        var codes = requested.Select(c => c.Trim().ToLowerInvariant()).Distinct().ToList();
        var known = await db.Permissions.CountAsync(p => codes.Contains(p.Code), cancellationToken);
        if (known != codes.Count)
        {
            throw AccessGuard.Rejected("Permissions", "İzinlerden bir veya birkaçı mevcut değil.");
        }

        guard.RequireHeldPermissions(codes);
        return codes;
    }

    public static async Task<Role> GetEditableRoleAsync(
        this IIdentityDbContext db,
        AccessGuard guard,
        Guid id,
        CancellationToken cancellationToken)
    {
        var tenantId = guard.TenantId;
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Role), id);

        if (role.Name == AccessGuard.TenantAdminRole)
        {
            throw AccessGuard.Rejected("Id", "TenantAdmin rolü değiştirilemez.");
        }

        return role;
    }
}
