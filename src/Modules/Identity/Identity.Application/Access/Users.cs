using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Identity.Application.Access;

public record UserAssignmentDto(Guid RoleId, string RoleName, Guid? CompanyId);
public record TenantUserDto(Guid UserId, string Email, string Status, IReadOnlyList<UserAssignmentDto> Assignments);

public record ListUsersQuery : IRequest<IReadOnlyList<TenantUserDto>>;

public class ListUsersHandler : IRequestHandler<ListUsersQuery, IReadOnlyList<TenantUserDto>>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ListUsersHandler(IIdentityDbContext db, AccessGuard guard)
    {
        _db = db;
        _guard = guard;
    }

    public async Task<IReadOnlyList<TenantUserDto>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
    {
        _guard.RequireTenantPermission("user.read");
        var tenantId = _guard.TenantId;
        var members = await _db.TenantUsers.Where(tu => tu.TenantId == tenantId)
            .OrderBy(tu => tu.User.Email)
            .Select(tu => new { tu.UserId, tu.User.Email, tu.Status })
            .ToListAsync(cancellationToken);

        var assignments = (await _db.UserRoles.Where(ur => ur.TenantId == tenantId)
                .Select(ur => new { ur.UserId, ur.RoleId, ur.Role.Name, ur.CompanyId })
                .ToListAsync(cancellationToken))
            .ToLookup(a => a.UserId, a => new UserAssignmentDto(a.RoleId, a.Name, a.CompanyId));

        return members.Select(m => new TenantUserDto(m.UserId, m.Email, m.Status, assignments[m.UserId].ToList())).ToList();
    }
}

public record SetUserAssignmentsCommand(Guid UserId, IReadOnlyList<RoleAssignment> Assignments) : IRequest<bool>;

public class SetUserAssignmentsHandler : IRequestHandler<SetUserAssignmentsCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public SetUserAssignmentsHandler(IIdentityDbContext db, AccessGuard guard)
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
                .Select(a => new UserRole(request.UserId, a.RoleId, tenantId, a.CompanyId)));
            await _db.SaveChangesAsync(cancellationToken);

            await _guard.EnsureAdministratorRemainsAsync(tenantId, cancellationToken);
        }, cancellationToken);

        return true;
    }
}

public record ChangeUserStatusCommand(Guid UserId, string Status) : IRequest<bool>;

public class ChangeUserStatusValidator : AbstractValidator<ChangeUserStatusCommand>
{
    public ChangeUserStatusValidator()
    {
        RuleFor(c => c.Status).Must(s => s is TenantUserStatus.Active or TenantUserStatus.Suspended)
            .WithMessage("Durum Active ya da Suspended olmalı.");
    }
}

public class ChangeUserStatusHandler : IRequestHandler<ChangeUserStatusCommand, bool>
{
    private readonly IIdentityDbContext _db;
    private readonly AccessGuard _guard;

    public ChangeUserStatusHandler(IIdentityDbContext db, AccessGuard guard)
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
