using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Users.Commands.SetUserAssignments;

public class SetUserAssignmentsCommandHandler : ICommandHandler<SetUserAssignmentsCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public SetUserAssignmentsCommandHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<bool> Handle(SetUserAssignmentsCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.manage");
        await _guard.ValidateAssignmentsAsync(request.Assignments, cancellationToken);
        var tenantId = _guard.TenantId;

        await _db.RunExclusiveAsync(tenantId, async () =>
        {
            if (!await _db.TenantUsers.AnyAsync(tu => tu.TenantId == tenantId && tu.UserId == request.UserId, cancellationToken))
            {
                throw new NotFoundException(nameof(User), request.UserId);
            }

            var current = await _db.UserRoles
                .Where(ur => ur.TenantId == tenantId && ur.UserId == request.UserId)
                .ToListAsync(cancellationToken);
            await _guard.RequireCoversRolesAsync(current.Select(ur => ur.RoleId), cancellationToken);

            _db.UserRoles.RemoveRange(current);
            await _db.SaveChangesAsync(cancellationToken);

            _db.UserRoles.AddRange(request.Assignments.Distinct()
                .Select(a => new UserRole(request.UserId, a.RoleId, tenantId, a.CompanyId, a.BranchId)));
            await _db.SaveChangesAsync(cancellationToken);

            await _guard.EnsureAdministratorRemainsAsync(tenantId, cancellationToken);
        }, cancellationToken);

        return true;
    }
}
