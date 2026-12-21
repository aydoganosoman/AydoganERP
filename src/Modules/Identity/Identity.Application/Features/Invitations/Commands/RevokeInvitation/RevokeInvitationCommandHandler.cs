using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Invitations.Commands.RevokeInvitation;

public class RevokeInvitationCommandHandler : ICommandHandler<RevokeInvitationCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public RevokeInvitationCommandHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<bool> Handle(RevokeInvitationCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.invite");
        var tenantId = _guard.TenantId;

        var invitation = await _db.Invitations.FirstOrDefaultAsync(i => i.Id == request.Id && i.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Invitation), request.Id);

        invitation.Revoke();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
