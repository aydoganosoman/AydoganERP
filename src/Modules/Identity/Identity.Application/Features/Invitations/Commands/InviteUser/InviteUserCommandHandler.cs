using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Invitations.Dtos;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Application.Features.Invitations.Commands.InviteUser;

public class InviteUserCommandHandler : ICommandHandler<InviteUserCommand, CreatedInvitationDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;
    private readonly ITenantDirectory _directory;

    public InviteUserCommandHandler(IIdentityDbContext db, AccessGuard guard, ITenantDirectory directory)
    {
        _db = db;
        _guard = guard;
        _directory = directory;
    }

    public async Task<CreatedInvitationDto> Handle(InviteUserCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.invite");
        await _guard.ValidateAssignmentsAsync(request.Assignments, cancellationToken);

        var tenantId = _guard.TenantId;
        var email = Invitation.NormalizeEmail(request.Email);

        if (await _db.TenantUsers.AnyAsync(tu => tu.TenantId == tenantId && tu.User.Email == email, cancellationToken))
        {
            throw AccessGuard.Rejected(nameof(request.Email), "Bu kullanıcı zaten üye.");
        }

        var now = DateTime.UtcNow;
        var open = await _db.Invitations
            .Where(i => i.TenantId == tenantId && i.Email == email && i.AcceptedAt == null && i.RevokedAt == null)
            .ToListAsync(cancellationToken);

        var limit = await _directory.GetUserLimitAsync(tenantId, cancellationToken);
        if (limit.HasValue)
        {
            var members = await _db.TenantUsers.CountAsync(tu => tu.TenantId == tenantId, cancellationToken);
            var waiting = await _db.Invitations.CountAsync(i => i.TenantId == tenantId && i.AcceptedAt == null
                && i.RevokedAt == null && i.ExpiresAt > now && i.Email != email, cancellationToken);
            if (members + waiting >= limit.Value)
            {
                throw AccessGuard.Rejected(nameof(request.Email),
                    $"Planınızın kullanıcı sınırına ulaştınız ({limit.Value}). Daha fazla kullanıcı için planınızı yükseltin.");
            }
        }

        open.ForEach(i => i.Revoke());

        var (invitation, token) = Invitation.Create(tenantId, email, _guard.CurrentUserId,
            request.Assignments.Distinct().Select(a => new InvitationAssignment(a.RoleId, a.CompanyId, a.BranchId)));

        _db.Invitations.Add(invitation);
        await _db.SaveChangesAsync(cancellationToken);

        return new CreatedInvitationDto(invitation.Id, invitation.Email, invitation.ExpiresAt, token);
    }
}
