using BuildingBlocks.Application.Messaging;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Dtos;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace Identity.Application.Features.Auth.Commands.ExchangeTenantToken;

public class ExchangeTenantTokenCommandHandler : ICommandHandler<ExchangeTenantTokenCommand, ExchangeTenantTokenResult>
{
    private readonly IIdentityDbContext _db;
    private readonly IJwtTokenService _tokenService;
    private readonly ITenantDirectory _directory;
    private readonly IBranchDirectory _branches;

    public ExchangeTenantTokenCommandHandler(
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

    public async Task<ExchangeTenantTokenResult> Handle(ExchangeTenantTokenCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);
        if (user is null)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Unauthorized);
        }

        var membership = await _db.TenantUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                tu => tu.UserId == request.UserId && tu.TenantId == request.TenantId && tu.Status == "Active",
                cancellationToken);

        if (membership is null && !user.IsGlobalSuperAdmin)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
        }

        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.TenantId, cancellationToken);
        if (tenant is null)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.BadRequest, Error: "Kiracı bulunamadı.");
        }

        var licenseAccess = await _directory.GetLicenseAccessAsync(request.TenantId, cancellationToken);
        if (!user.IsGlobalSuperAdmin && (licenseAccess is null || !licenseAccess.IsAllowed))
        {
            return new ExchangeTenantTokenResult(
                ExchangeTenantTokenOutcome.TenantDenied,
                Error: licenseAccess?.DenialMessage ?? TenantSuspended.Message,
                DenialCode: licenseAccess?.DenialCode ?? TenantSuspended.Code);
        }

        var activeCompanies = await _directory.GetActiveCompaniesAsync(request.TenantId, cancellationToken);

        var isVisitingSuperAdmin = user.IsGlobalSuperAdmin && membership is null;
        var assignments = await _db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == request.UserId && ur.TenantId == request.TenantId)
            .Select(ur => new { ur.RoleId, ur.Role.Name, ur.CompanyId, ur.BranchId })
            .ToListAsync(cancellationToken);

        var companies = isVisitingSuperAdmin || assignments.Any(a => a.CompanyId == null)
            ? activeCompanies
            : activeCompanies.Where(c => assignments.Any(a => a.CompanyId == c.Id)).ToList();

        var company = request.CompanyId.HasValue
            ? companies.FirstOrDefault(c => c.Id == request.CompanyId.Value)
            : companies.FirstOrDefault(c => c.IsDefault) ?? companies.FirstOrDefault();

        if (company is null)
        {
            return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
        }

        var activeBranches = await _branches.GetActiveBranchesAsync(request.TenantId, company.Id, cancellationToken);
        var canAccessAllBranches = isVisitingSuperAdmin ||
            assignments.Any(a => a.CompanyId == null || (a.CompanyId == company.Id && a.BranchId == null));

        var accessibleBranches = canAccessAllBranches
            ? activeBranches
            : activeBranches.Where(b => assignments.Any(a => a.CompanyId == company.Id && a.BranchId == b.Id)).ToList();

        bool isAllBranchesScope;
        BranchInfo? selectedBranch;
        if (request.AllBranches == true)
        {
            if (!canAccessAllBranches)
            {
                return new ExchangeTenantTokenResult(ExchangeTenantTokenOutcome.Forbid);
            }

            isAllBranchesScope = true;
            selectedBranch = null;
        }
        else if (request.BranchId.HasValue)
        {
            selectedBranch = accessibleBranches.FirstOrDefault(b => b.Id == request.BranchId.Value);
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
        var enabledFeatures = await _directory.GetEnabledFeaturesAsync(request.TenantId, cancellationToken);

        return new ExchangeTenantTokenResult(
            ExchangeTenantTokenOutcome.Success,
            new TokenExchangeResponse(
                token,
                request.TenantId,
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
