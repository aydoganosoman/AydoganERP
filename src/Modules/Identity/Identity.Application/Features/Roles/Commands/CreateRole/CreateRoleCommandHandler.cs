using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Roles.Common;
using Identity.Application.Features.Roles.Dtos;
using Identity.Domain.Entities;

namespace Identity.Application.Features.Roles.Commands.CreateRole;

public class CreateRoleCommandHandler : ICommandHandler<CreateRoleCommand, RoleDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public CreateRoleCommandHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<RoleDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.manage");
        var codes = await _db.ResolvePermissionsAsync(_guard, request.Permissions, cancellationToken);

        var role = new Role(Guid.NewGuid(), request.Name, _guard.TenantId);
        _db.Roles.Add(role);
        _db.RolePermissions.AddRange(codes.Select(code => new RolePermission(role.Id, code)));
        await _db.SaveChangesAsync(cancellationToken);

        return new RoleDto(role.Id, role.Name, false, codes.Order().ToList());
    }
}
