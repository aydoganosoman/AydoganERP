using Identity.Application.Abstractions;
using Identity.Application.Features.Auth.Commands.ExchangeTenantToken;
using Identity.Application.Features.Auth.Dtos;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Application.Common;

public sealed class TenantTokenIssuer
{
    private readonly IIdentityDbContext _db;
    private readonly IJwtTokenService _tokenService;
    private readonly ITenantDirectory _directory;
    private readonly IBranchDirectory _branches;

    public TenantTokenIssuer(
        IIdentityDbContext db,
        IJwtTokenService tokenService,
        ITenantDirectory directory,
        IBranchDirectory branches)
    {
        _db = db;
        _tokenService = tokenService;
        _directory = directory;
        _branches = branches;
    }

    public async Task<ExchangeTenantTokenResult> IssueAsync(
        User user,
        Guid tenantId,
        Guid? companyId,
        Guid? branchId,
        bool? allBranches,
        CancellationToken cancellationToken)
    {
        var membership = await _db.TenantUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                tu => tu.UserId == user.Id && tu.TenantId == tenantId && tu.Status == TenantUserStatus.Active,
                cancellationToken);

        if (membership is null && !user.IsGlobalSuperAdmin)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
        }

        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.BadRequest, Error: "Kiracı bulunamadı.");
        }

        var licenseAccess = await _directory.GetLicenseAccessAsync(tenantId, cancellationToken);
        if (!user.IsGlobalSuperAdmin && (licenseAccess is null || !licenseAccess.IsAllowed))
        {
            return new ExchangeTenantTokenResult(
                ExchangeTenantTokenOutcome.TenantDenied,
                Error: licenseAccess?.DenialMessage ?? TenantSuspended.Message,
                DenialCode: licenseAccess?.DenialCode ?? TenantSuspended.Code);
        }

        var activeCompanies = await _directory.GetActiveCompaniesAsync(tenantId, cancellationToken);

        var isVisitingSuperAdmin = user.IsGlobalSuperAdmin && membership is null;
        var assignments = await _db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id && ur.TenantId == tenantId)
            .Select(ur => new { ur.RoleId, ur.Role.Name, ur.CompanyId, ur.BranchId })
            .ToListAsync(cancellationToken);

        var companies = isVisitingSuperAdmin || assignments.Any(a => a.CompanyId == null)
            ? activeCompanies
            : activeCompanies.Where(c => assignments.Any(a => a.CompanyId == c.Id)).ToList();

        var company = companyId.HasValue
            ? companies.FirstOrDefault(c => c.Id == companyId.Value)
            : companies.FirstOrDefault(c => c.IsDefault) ?? companies.FirstOrDefault();

        if (company is null)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
        }

        var activeBranches = await _branches.GetActiveBranchesAsync(tenantId, company.Id, cancellationToken);
        var canAccessAllBranches = isVisitingSuperAdmin ||
            assignments.Any(a => a.CompanyId == null || (a.CompanyId == company.Id && a.BranchId == null));

        var accessibleBranches = canAccessAllBranches
            ? activeBranches
            : activeBranches.Where(b => assignments.Any(a => a.CompanyId == company.Id && a.BranchId == b.Id)).ToList();

        bool isAllBranchesScope;
        BranchInfo? selectedBranch;
        if (allBranches == true)
        {
            if (!canAccessAllBranches)
            {
                return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
            }

            isAllBranchesScope = true;
            selectedBranch = null;
        }
        else if (branchId.HasValue)
        {
            selectedBranch = accessibleBranches.FirstOrDefault(b => b.Id == branchId.Value);
            if (selectedBranch is null)
            {
                return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
            }

            isAllBranchesScope = false;
        }
        else
        {
            selectedBranch = accessibleBranches.FirstOrDefault(b => b.IsDefault) ?? accessibleBranches.FirstOrDefault();
            if (selectedBranch is null)
            {
                return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
            }

            isAllBranchesScope = false;
        }

        List<string> roles;
        List<string> permissions;
        List<string> tenantPermissions;

        if (isVisitingSuperAdmin)
        {
            roles = new List<string> { "SuperAdmin" };
            permissions = await _db.Permissions.AsNoTracking().Select(p => p.Code).ToListAsync(cancellationToken);
            tenantPermissions = permissions;
        }
        else
        {
            var effective = isAllBranchesScope
                ? assignments.Where(a => a.CompanyId == null || (a.CompanyId == company.Id && a.BranchId == null)).ToList()
                : assignments.Where(a => a.CompanyId == null || (a.CompanyId == company.Id && (a.BranchId == null || a.BranchId == selectedBranch!.Id))).ToList();
            var roleIds = effective.Select(a => a.RoleId).ToList();

            roles = effective.Select(a => a.Name).Distinct().ToList();
            permissions = await _db.RolePermissions
                .AsNoTracking()
                .Where(rp => roleIds.Contains(rp.RoleId))
                .Select(rp => rp.PermissionCode)
                .Distinct()
                .ToListAsync(cancellationToken);

            var tenantRoleIds = effective.Where(a => a.CompanyId == null && a.BranchId == null).Select(a => a.RoleId).ToList();
            tenantPermissions = await _db.RolePermissions
                .AsNoTracking()
                .Where(rp => tenantRoleIds.Contains(rp.RoleId))
                .Select(rp => rp.PermissionCode)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        var token = _tokenService.GenerateTenantToken(
            user,
            tenant,
            roles,
            permissions,
            company.Id,
            tenantPermissions,
            selectedBranch?.Id,
            isAllBranchesScope,
            canAccessAllBranches);
        var enabledFeatures = await _directory.GetEnabledFeaturesAsync(tenantId, cancellationToken);

        return new ExchangeTenantTokenResult(
            ExchangeTenantTokenOutcome.Success,
            new TokenExchangeResponse(
                token,
                tenantId,
                tenant.Name,
                company.Id,
                company.Name,
                companies,
                roles,
                permissions,
                licenseAccess?.EffectiveStatus,
                licenseAccess?.LicenseEndsAt,
                licenseAccess?.TrialEndsAt,
                licenseAccess?.RemainingDays,
                enabledFeatures,
                selectedBranch?.Id,
                selectedBranch?.Name,
                isAllBranchesScope,
                canAccessAllBranches,
                accessibleBranches));
    }
}
