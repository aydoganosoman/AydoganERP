using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Roles.Common;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Roles.Commands.DeleteRole;

public class DeleteRoleCommandHandler : ICommandHandler<DeleteRoleCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public DeleteRoleCommandHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<bool> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.manage");
        var role = await _db.GetEditableRoleAsync(_guard, request.Id, cancellationToken);
        await _guard.RequireCoversRolesAsync(new[] { role.Id }, cancellationToken);

        if (await _db.UserRoles.AnyAsync(ur => ur.RoleId == role.Id, cancellationToken))
        {
            throw AccessGuard.Rejected("Id", "Rol kullanıcılara atanmış.");
        }

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
