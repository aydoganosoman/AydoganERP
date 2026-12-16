using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Access;

public record PermissionDto(string Code, string Description);
public record RoleDto(Guid Id, string Name, bool IsSystem, IReadOnlyList<string> Permissions);

public record ListPermissionsQuery : IRequest<IReadOnlyList<PermissionDto>>;

public class ListPermissionsHandler : IRequestHandler<ListPermissionsQuery, IReadOnlyList<PermissionDto>>
{
    private readonly IIdentityDbContext _db;

    public ListPermissionsHandler(IIdentityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PermissionDto>> Handle(ListPermissionsQuery request, CancellationToken cancellationToken) =>
        await _db.Permissions.OrderBy(p => p.Code).Select(p => new PermissionDto(p.Code, p.Description)).ToListAsync(cancellationToken);
}

public record ListRolesQuery : IRequest<IReadOnlyList<RoleDto>>;

public class ListRolesHandler : IRequestHandler<ListRolesQuery, IReadOnlyList<RoleDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ListRolesHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<RoleDto>> Handle(ListRolesQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.read");
        var tenantId = _guard.TenantId;
        var roles = await _db.Roles.Where(r => r.TenantId == tenantId || r.TenantId == null)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var roleIds = roles.Select(r => r.Id).ToList();
        var permissions = (await _db.RolePermissions.Where(rp => roleIds.Contains(rp.RoleId)).ToListAsync(cancellationToken))
            .ToLookup(rp => rp.RoleId, rp => rp.PermissionCode);

        return roles.Select(r => new RoleDto(r.Id, r.Name, r.TenantId == null, permissions[r.Id].Order().ToList())).ToList();
    }
}

public abstract class RoleValidator<T> : AbstractValidator<T>
{
    protected void ValidateRole(Func<T, string> name, Func<T, IReadOnlyList<string>> permissions)
    {
        RuleFor(c => name(c)).NotEmpty().MaximumLength(100).OverridePropertyName("Name")
            .Must(n => !string.Equals(n?.Trim(), AccessGuard.TenantAdminRole, StringComparison.OrdinalIgnoreCase))
            .WithMessage("This role name is reserved.");
        RuleFor(c => permissions(c)).NotEmpty().OverridePropertyName("Permissions");
    }
}

internal static class RolePermissionRules
{
    public static async Task<List<string>> ResolveAsync(this IIdentityDbContext db, AccessGuard guard, IReadOnlyList<string> requested,
        CancellationToken cancellationToken)
    {
        var codes = requested.Select(c => c.Trim().ToLowerInvariant()).Distinct().ToList();
        var known = await db.Permissions.CountAsync(p => codes.Contains(p.Code), cancellationToken);
        if (known != codes.Count)
        {
            throw AccessGuard.Rejected("Permissions", "One or more permissions do not exist.");
        }

        guard.RequireHeldPermissions(codes);
        return codes;
    }
}

public record CreateRoleCommand(string Name, IReadOnlyList<string> Permissions) : IRequest<RoleDto>;

public class CreateRoleValidator : RoleValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        ValidateRole(c => c.Name, c => c.Permissions);
    }
}

public class CreateRoleHandler : IRequestHandler<CreateRoleCommand, RoleDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public CreateRoleHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<RoleDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.manage");
        var codes = await _db.ResolveAsync(_guard, request.Permissions, cancellationToken);

        var role = new Role(Guid.NewGuid(), request.Name, _guard.TenantId);
        _db.Roles.Add(role);
        _db.RolePermissions.AddRange(codes.Select(code => new RolePermission(role.Id, code)));
        await _db.SaveChangesAsync(cancellationToken);

        return new RoleDto(role.Id, role.Name, false, codes.Order().ToList());
    }
}

public record UpdateRolePermissionsCommand(Guid Id, string Name, IReadOnlyList<string> Permissions) : IRequest<RoleDto>;

public class UpdateRolePermissionsValidator : RoleValidator<UpdateRolePermissionsCommand>
{
    public UpdateRolePermissionsValidator()
    {
        ValidateRole(c => c.Name, c => c.Permissions);
    }
}

public class UpdateRolePermissionsHandler : IRequestHandler<UpdateRolePermissionsCommand, RoleDto>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public UpdateRolePermissionsHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<RoleDto> Handle(UpdateRolePermissionsCommand request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("role.manage");
        var role = await _db.GetEditableRoleAsync(_guard, request.Id, cancellationToken);
        await _guard.RequireCoversRolesAsync(new[] { role.Id }, cancellationToken);
        var codes = await _db.ResolveAsync(_guard, request.Permissions, cancellationToken);

        role.Rename(request.Name);
        _db.RolePermissions.RemoveRange(await _db.RolePermissions.Where(rp => rp.RoleId == role.Id).ToListAsync(cancellationToken));
        _db.RolePermissions.AddRange(codes.Select(code => new RolePermission(role.Id, code)));
        await _db.SaveChangesAsync(cancellationToken);

        return new RoleDto(role.Id, role.Name, false, codes.Order().ToList());
    }
}

public record DeleteRoleCommand(Guid Id) : IRequest<bool>;

public class DeleteRoleHandler : IRequestHandler<DeleteRoleCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public DeleteRoleHandler(IIdentityDbContext db, AccessGuard guard)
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
            throw AccessGuard.Rejected("Id", "The role is assigned to users.");
        }

        _db.Roles.Remove(role);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal static class RoleLookup
{
    /// <summary>Only the tenant's own custom roles can change; TenantAdmin stays complete.</summary>
    public static async Task<Role> GetEditableRoleAsync(this IIdentityDbContext db, AccessGuard guard, Guid id, CancellationToken cancellationToken)
    {
        var tenantId = guard.TenantId;
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Role), id);

        if (role.Name == AccessGuard.TenantAdminRole)
        {
            throw AccessGuard.Rejected("Id", "The TenantAdmin role cannot be changed.");
        }

        return role;
    }
}
