using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Invitations.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Invitations.Queries.ListInvitations;

public class ListInvitationsQueryHandler : IQueryHandler<ListInvitationsQuery, IReadOnlyList<InvitationDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ListInvitationsQueryHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<InvitationDto>> Handle(ListInvitationsQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.read");
        var tenantId = _guard.TenantId;
        var now = DateTime.UtcNow;
        var invitations = await _db.Invitations.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.Email)
            .ToListAsync(cancellationToken);

        return invitations.Select(i => new InvitationDto(i.Id, i.Email, i.ExpiresAt,
            i.Assignments.Select(a => new RoleAssignment(a.RoleId, a.CompanyId, a.BranchId)).ToList())).ToList();
    }
}
