using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Users.Commands.ChangeUserStatus;

public class ChangeUserStatusCommandHandler : ICommandHandler<ChangeUserStatusCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ChangeUserStatusCommandHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<bool> Handle(ChangeUserStatusCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.manage");
        var tenantId = _guard.TenantId;

        await _db.RunExclusiveAsync(tenantId, async () =>
        {
            var member = await _db.TenantUsers
                .FirstOrDefaultAsync(tu => tu.TenantId == tenantId && tu.UserId == request.UserId, cancellationToken)
                ?? throw new NotFoundException(nameof(User), request.UserId);

            var roleIds = await _db.UserRoles
                .Where(ur => ur.TenantId == tenantId && ur.UserId == request.UserId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);
            await _guard.RequireCoversRolesAsync(roleIds, cancellationToken);

            member.UpdateStatus(request.Status);
            await _db.SaveChangesAsync(cancellationToken);

            await _guard.EnsureAdministratorRemainsAsync(tenantId, cancellationToken);
        }, cancellationToken);

        return true;
    }
}
