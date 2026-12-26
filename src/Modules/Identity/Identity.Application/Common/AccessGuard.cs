using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Identity.Application.Common;

/// <summary>Holds the rules that stop users from widening their own or anyone else's access.</summary>
public class AccessGuard
{
    public const string TenantAdminRole = "TenantAdmin";

    private readonly IIdentityDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantDirectory _directory;
    private readonly IBranchDirectory _branches;

    public AccessGuard(
        IIdentityDbContext db,
        ITenantContext tenantContext,
        ICurrentUserService currentUser,
        ITenantDirectory directory,
        IBranchDirectory branches)
    {
        _db = db;
        _tenantContext = tenantContext;
        _currentUser = currentUser;
        _directory = directory;
        _branches = branches;
    }

    public Guid TenantId => _tenantContext.TenantId ?? throw new ForbiddenAccessException();

    public Guid CurrentUserId => _currentUser.UserId ?? throw new ForbiddenAccessException();

    public static ValidationException Rejected(string field, string message) =>
        new(new[] { new ValidationFailure(field, message) });

    public void RequireTenantPermission(string permission)
    {
        if (!_currentUser.HasTenantPermission(permission))
        {
            throw new ForbiddenAccessException();
        }
    }

    public void RequireHeldPermissions(IEnumerable<string> permissionCodes)
    {
        if (!_currentUser.IsSuperAdmin && permissionCodes.Any(code => !_currentUser.TenantPermissions.Contains(code)))
        {
            throw new ForbiddenAccessException();
        }
    }

    public async Task RequireCoversRolesAsync(IEnumerable<Guid> roleIds, CancellationToken cancellationToken)
    {
        var ids = roleIds.Distinct().ToList();
        var codes = await _db.RolePermissions
            .Where(rp => ids.Contains(rp.RoleId))
            .Select(rp => rp.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);

        RequireHeldPermissions(codes);
    }

    public async Task ValidateAssignmentsAsync(IReadOnlyCollection<RoleAssignment> assignments, CancellationToken cancellationToken)
    {
        var tenantId = TenantId;
        var roleIds = assignments.Select(a => a.RoleId).Distinct().ToList();
        var knownRoles = await _db.Roles
            .Where(r => roleIds.Contains(r.Id) && (r.TenantId == tenantId || r.TenantId == null))
            .CountAsync(cancellationToken);

        if (knownRoles != roleIds.Count)
        {
            throw Rejected("Assignments", "Rollerden bir veya birkaçı bu kiracıya ait değil.");
        }

        var companies = (await _directory.GetActiveCompaniesAsync(tenantId, cancellationToken)).Select(c => c.Id).ToHashSet();
        if (assignments.Any(a => a.CompanyId.HasValue && !companies.Contains(a.CompanyId.Value)))
        {
            throw Rejected("Assignments", "Firmalardan bir veya birkaçı bu kiracıya ait değil.");
        }

        if (assignments.Any(a => a.BranchId.HasValue && !a.CompanyId.HasValue))
        {
            throw Rejected("Assignments", "Şube ataması için firma seçimi zorunludur.");
        }

        if (assignments.Any(a => a.BranchId.HasValue))
        {
            var branchesById = (await _branches.GetActiveBranchesForTenantAsync(tenantId, cancellationToken))
                .ToDictionary(b => b.Id, b => b.CompanyId);

            if (assignments.Any(a => a.BranchId.HasValue &&
                (!branchesById.TryGetValue(a.BranchId.Value, out var branchCompanyId) || branchCompanyId != a.CompanyId)))
            {
                throw Rejected("Assignments", "Şubelerden bir veya birkaçı seçili firmaya ait değil veya aktif değil.");
            }
        }

        await RequireCoversRolesAsync(roleIds, cancellationToken);
    }

    public async Task EnsureAdministratorRemainsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var activeAdminExists = await _db.UserRoles.AnyAsync(ur =>
            ur.TenantId == tenantId &&
            ur.CompanyId == null &&
            ur.BranchId == null &&
            ur.Role.Name == TenantAdminRole &&
            _db.TenantUsers.Any(tu => tu.TenantId == tenantId && tu.UserId == ur.UserId && tu.Status == TenantUserStatus.Active),
            cancellationToken);

        if (!activeAdminExists)
        {
            throw Rejected("TenantAdmin", "Kiracıda en az bir aktif, kiracı genelinde yetkili TenantAdmin kalmalı.");
        }
    }
}
