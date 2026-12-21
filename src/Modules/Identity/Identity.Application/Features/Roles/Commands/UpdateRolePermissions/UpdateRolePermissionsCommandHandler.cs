using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Roles.Common;
using Identity.Application.Features.Roles.Dtos;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Features.Roles.Commands.UpdateRolePermissions;

public class UpdateRolePermissionsCommandHandler : ICommandHandler<UpdateRolePermissionsCommand, RoleDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public UpdateRolePermissionsCommandHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<RoleDto> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.manage");
        var role = await _db.GetEditableRoleAsync(_guard, request.Id, cancellationToken);
        await _guard.RequireCoversRolesAsync(new[] { role.Id }, cancellationToken);
        var codes = await _db.ResolvePermissionsAsync(_guard, request.Permissions, cancellationToken);

        role.Rename(request.Name);
        _db.RolePermissions.RemoveRange(await _db.RolePermissions.Where(rp => rp.RoleId == role.Id).ToListAsync(cancellationToken));
        _db.RolePermissions.AddRange(codes.Select(code => new RolePermission(role.Id, code)));
        await _db.SaveChangesAsync(cancellationToken);

        return new RoleDto(role.Id, role.Name, false, codes.Order().ToList());
    }
}
