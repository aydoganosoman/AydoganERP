using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Carter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Services;
using TenantManagement.Contracts;

namespace Identity.Endpoints.Endpoints;

public class IdentityModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity");

        // 1. User Registration (Optional: Create Tenant in same request)
        group.MapPost("/register", async (RegisterRequest request, IdentityDbContext db, IPasswordHasher passwordHasher, ITenantProvisioningService tenants, CancellationToken cancellationToken) =>
        {
            var email = request.Email.ToLowerInvariant().Trim();
            if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            {
                return Results.BadRequest("Bu e-posta ile kayıtlı bir kullanıcı zaten var.");
            }

            if (request.Password is not { Length: >= 8 and <= 72 })
            {
                return Results.BadRequest("Şifre 8 ile 72 karakter arasında olmalı.");
            }

            var wantsTenant = !string.IsNullOrWhiteSpace(request.TenantName) && !string.IsNullOrWhiteSpace(request.Subdomain);
            if (wantsTenant && !await tenants.IsSubdomainAvailableAsync(request.Subdomain!, cancellationToken))
            {
                return Results.BadRequest("Bu alt alan adı zaten kullanılıyor.");
            }

            var user = new User(Guid.NewGuid(), email, passwordHasher.HashPassword(request.Password));

            // User, tenant and event share one transaction: a failure leaves nothing behind.
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);

            Guid? tenantId = null;
            if (wantsTenant)
            {
                // Membership and the TenantAdmin role follow asynchronously from TenantCreatedConsumer.
                tenantId = await tenants.CreateTenantAsync(
                    new NewTenant(request.TenantName!, request.Subdomain!, request.CustomDomain, request.Plan ?? "Basic", user.Id),
                    transaction.GetDbTransaction(),
                    cancellationToken);

                if (tenantId is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Results.Conflict("Bu alt alan adı ya da özel alan adı zaten kullanılıyor.");
                }
            }

            await transaction.CommitAsync(cancellationToken);

            return Results.Ok(new
            {
                UserId = user.Id,
                Email = user.Email,
                TenantId = tenantId,
                TenantProvisioning = tenantId.HasValue
            });
        }).AllowAnonymous();

        // 2. Global Login (returns user-scoped token and tenant list)
        group.MapPost("/login", async (LoginRequest request, IdentityDbContext db, IPasswordHasher passwordHasher, IJwtTokenService tokenService) =>
        {
            var email = request.Email.ToLowerInvariant().Trim();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || !passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                return Results.Unauthorized();
            }

            var memberships = await ActiveMembershipsAsync(db, user.Id, CancellationToken.None);

            var userToken = tokenService.GenerateUserToken(user);

            return Results.Ok(new LoginResponse(
                user.Id,
                user.Email,
                user.IsGlobalSuperAdmin,
                userToken,
                memberships
            ));
        }).AllowAnonymous();

        // The signed-in user's current memberships, so the app can offer tenants granted after login.
        // Either the user token or a tenant token identifies the user.
        group.MapGet("/memberships", [Authorize] async (HttpContext context, IdentityDbContext db, CancellationToken cancellationToken) =>
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await ActiveMembershipsAsync(db, userId, cancellationToken));
        });

        // 3. Tenant Token Exchange (Exchange User JWT -> Tenant JWT)
        // Requires Authorize (Authentication header containing User JWT)
        group.MapPost("/token", [Authorize] async (TokenExchangeRequest request, HttpContext context, IdentityDbContext db, IJwtTokenService tokenService, ITenantDirectory directory, CancellationToken cancellationToken) =>
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            var user = await db.Users.FindAsync(userId);
            if (user == null)
            {
                return Results.Unauthorized();
            }

            // Check if user is member of target tenant
            var membership = await db.TenantUsers
                .FirstOrDefaultAsync(tu => tu.UserId == userId && tu.TenantId == request.TenantId && tu.Status == "Active");

            if (membership == null && !user.IsGlobalSuperAdmin)
            {
                return Results.Forbid();
            }

            var tenant = await db.Tenants.FindAsync(request.TenantId);
            if (tenant == null)
            {
                return Results.BadRequest("Kiracı bulunamadı.");
            }

            // A suspended or expired tenant stays closed to its own users; the global SuperAdmin may still enter it.
            var licenseAccess = await directory.GetLicenseAccessAsync(request.TenantId, cancellationToken);
            if (!user.IsGlobalSuperAdmin && (licenseAccess is null || !licenseAccess.IsAllowed))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: licenseAccess?.DenialMessage ?? TenantSuspended.Message,
                    extensions: new Dictionary<string, object?>
                    {
                        [TenantSuspended.CodeKey] = licenseAccess?.DenialCode ?? TenantSuspended.Code
                    });
            }

            var activeCompanies = await directory.GetActiveCompaniesAsync(request.TenantId, cancellationToken);

            // A company-scoped role opens only that company; a tenant-wide role opens all of them.
            var isVisitingSuperAdmin = user.IsGlobalSuperAdmin && membership == null;
            var assignments = await db.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == request.TenantId)
                .Select(ur => new { ur.RoleId, ur.Role.Name, ur.CompanyId })
                .ToListAsync(cancellationToken);

            var companies = isVisitingSuperAdmin || assignments.Any(a => a.CompanyId == null)
                ? activeCompanies
                : activeCompanies.Where(c => assignments.Any(a => a.CompanyId == c.Id)).ToList();

            // The company in the token is the only one this session can reach; switching means a new token.
            var company = request.CompanyId.HasValue
                ? companies.FirstOrDefault(c => c.Id == request.CompanyId.Value)
                : companies.FirstOrDefault(c => c.IsDefault) ?? companies.FirstOrDefault();

            if (company == null)
            {
                return Results.Forbid();
            }

            List<string> roles;
            List<string> permissions;
            List<string> tenantPermissions;

            if (isVisitingSuperAdmin)
            {
                // Global SuperAdmin accessing a tenant they aren't explicitly assigned to:
                // Grant temporary "SuperAdmin" roles with full permissions
                roles = new List<string> { "SuperAdmin" };
                permissions = await db.Permissions.Select(p => p.Code).ToListAsync(cancellationToken);
                tenantPermissions = permissions;
            }
            else
            {
                var effective = assignments.Where(a => a.CompanyId == null || a.CompanyId == company.Id).ToList();
                var roleIds = effective.Select(a => a.RoleId).ToList();

                roles = effective.Select(a => a.Name).Distinct().ToList();
                permissions = await db.RolePermissions
                    .Where(rp => roleIds.Contains(rp.RoleId))
                    .Select(rp => rp.PermissionCode)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                // Only tenant-wide roles may act beyond the active company.
                var tenantRoleIds = effective.Where(a => a.CompanyId == null).Select(a => a.RoleId).ToList();
                tenantPermissions = await db.RolePermissions
                    .Where(rp => tenantRoleIds.Contains(rp.RoleId))
                    .Select(rp => rp.PermissionCode)
                    .Distinct()
                    .ToListAsync(cancellationToken);
            }

            var token = tokenService.GenerateTenantToken(user, tenant, roles, permissions, company.Id, tenantPermissions);
            var enabledFeatures = await directory.GetEnabledFeaturesAsync(request.TenantId, cancellationToken);

            return Results.Ok(new TokenExchangeResponse(
                token, request.TenantId, tenant.Name, company.Id, company.Name, companies, roles, permissions,
                licenseAccess?.EffectiveStatus, licenseAccess?.LicenseEndsAt, licenseAccess?.TrialEndsAt, licenseAccess?.RemainingDays,
                enabledFeatures));
        });
    }

    private static Task<List<TenantMembershipDto>> ActiveMembershipsAsync(IdentityDbContext db, Guid userId, CancellationToken cancellationToken) =>
        db.TenantUsers
            .Where(tu => tu.UserId == userId && tu.Status == "Active")
            .OrderBy(tu => tu.Tenant.Name)
            .Select(tu => new TenantMembershipDto(tu.TenantId, tu.Tenant.Name, tu.Tenant.Subdomain, tu.Tenant.IsActive))
            .ToListAsync(cancellationToken);
}

public record RegisterRequest(
    string Email, 
    string Password, 
    string? TenantName = null,
    string? Subdomain = null,
    string? CustomDomain = null,
    string? Plan = null
);

public record LoginRequest(string Email, string Password);

public record TenantMembershipDto(Guid TenantId, string TenantName, string Subdomain, bool IsActive);

public static class TenantSuspended
{
    public const string Message = "Bu kiracı askıya alınmış. Lütfen sistem yöneticisiyle iletişime geçin.";

    /// <summary>A machine-readable marker, so clients need not match the message.</summary>
    public const string CodeKey = "code";
    public const string Code = "tenant_suspended";
}

public record LoginResponse(
    Guid UserId, 
    string Email, 
    bool IsGlobalSuperAdmin, 
    string UserToken, 
    List<TenantMembershipDto> TenantMemberships
);

public record TokenExchangeRequest(Guid TenantId, Guid? CompanyId = null);

public record TokenExchangeResponse(
    string AccessToken,
    Guid TenantId,
    string TenantName,
    Guid CompanyId,
    string CompanyName,
    IReadOnlyList<CompanyInfo> Companies,
    List<string> Roles,
    List<string> Permissions,
    string? LicenseStatus = null,
    DateTime? LicenseEndsAt = null,
    DateTime? TrialEndsAt = null,
    int? RemainingDays = null,
    IReadOnlyList<string>? Features = null
);
