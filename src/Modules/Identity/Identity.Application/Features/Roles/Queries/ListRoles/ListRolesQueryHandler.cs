using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Roles.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Roles.Queries.ListRoles;

public class ListRolesQueryHandler : IQueryHandler<ListRolesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ListRolesQueryHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<RoleDto>> Handle(ListRolesQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.read");
        var tenantId = _guard.TenantId;
        var roles = await _db.Roles
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId || r.TenantId == null)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var roleIds = roles.Select(r => r.Id).ToList();
        var permissions = (await _db.RolePermissions
                .AsNoTracking()
                .Where(rp => roleIds.Contains(rp.RoleId))
                .ToListAsync(cancellationToken))
            .ToLookup(rp => rp.RoleId, rp => rp.PermissionCode);

        return roles.Select(r => new RoleDto(r.Id, r.Name, r.TenantId == null, permissions[r.Id].Order().ToList())).ToList();
    }
}
