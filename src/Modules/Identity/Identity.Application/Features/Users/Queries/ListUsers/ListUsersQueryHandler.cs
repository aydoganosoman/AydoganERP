using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Users.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Users.Queries.ListUsers;

public class ListUsersQueryHandler : IQueryHandler<ListUsersQuery, IReadOnlyList<TenantUserDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ListUsersQueryHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<TenantUserDto>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.read");
        var tenantId = _guard.TenantId;
        var members = await _db.TenantUsers
            .AsNoTracking()
            .Where(tu => tu.TenantId == tenantId)
            .OrderBy(tu => tu.User.Email)
            .Select(tu => new
            {
                tu.UserId,
                tu.User.Email,
                tu.Status,
                tu.User.LastLoginAt,
                tu.User.LastLoginIp,
                tu.User.LastLoginDevice
            })
            .ToListAsync(cancellationToken);

        var assignments = (await _db.UserRoles
                .AsNoTracking()
                .Where(ur => ur.TenantId == tenantId)
                .Select(ur => new { ur.UserId, ur.RoleId, ur.Role.Name, ur.CompanyId, ur.BranchId })
                .ToListAsync(cancellationToken))
            .ToLookup(a => a.UserId, a => new UserAssignmentDto(a.RoleId, a.Name, a.CompanyId, a.BranchId));

        return members
            .Select(m => new TenantUserDto(
                m.UserId,
                m.Email,
                m.Status,
                assignments[m.UserId].ToList(),
                m.LastLoginAt,
                m.LastLoginIp,
                m.LastLoginDevice))
            .ToList();
    }
}
