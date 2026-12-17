using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Infrastructure.Services;

public class TenantMemberDirectory : ITenantMemberDirectory
{
    private readonly IdentityDbContext _db;

    public TenantMemberDirectory(IdentityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountMembersAsync(IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken = default)
    {
        if (tenantIds.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        return await _db.TenantUsers.AsNoTracking()
            .Where(tu => tenantIds.Contains(tu.TenantId))
            .GroupBy(tu => tu.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.TenantId, g => g.Count, cancellationToken);
    }

    public async Task<IReadOnlyList<TenantMember>> GetMembersAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var members = await _db.TenantUsers.AsNoTracking()
            .Where(tu => tu.TenantId == tenantId)
            .OrderBy(tu => tu.User.Email)
            .Select(tu => new { tu.UserId, tu.User.Email, tu.Status })
            .ToListAsync(cancellationToken);

        var roles = (await _db.UserRoles.AsNoTracking()
                .Where(ur => ur.TenantId == tenantId)
                .Select(ur => new { ur.UserId, ur.Role.Name, ur.CompanyId })
                .ToListAsync(cancellationToken))
            .ToLookup(r => r.UserId, r => new TenantMemberRole(r.Name, r.CompanyId));

        return members.Select(m => new TenantMember(m.UserId, m.Email, m.Status, roles[m.UserId].ToList())).ToList();
    }

    public async Task<IReadOnlyList<PendingInvitation>> GetPendingInvitationsAsync(Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var invitations = await _db.Invitations.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.Email)
            .ToListAsync(cancellationToken);

        var roleIds = invitations.SelectMany(i => i.Assignments.Select(a => a.RoleId)).Distinct().ToList();
        var roleNames = await _db.Roles.AsNoTracking()
            .Where(r => roleIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);

        return invitations.Select(i => new PendingInvitation(i.Id, i.Email, i.ExpiresAt,
            i.Assignments.Select(a => roleNames.GetValueOrDefault(a.RoleId)).OfType<string>().Distinct().ToList())).ToList();
    }
}
