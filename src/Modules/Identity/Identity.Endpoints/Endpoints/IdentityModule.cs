using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Carter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Services;

namespace Identity.Endpoints.Endpoints;

public class IdentityModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity");

        // 1. User Registration (Optional: Create Tenant in same request)
        group.MapPost("/register", async (RegisterRequest request, IdentityDbContext db, IPasswordHasher passwordHasher) =>
        {
            var email = request.Email.ToLowerInvariant().Trim();
            if (await db.Users.AnyAsync(u => u.Email == email))
            {
                return Results.BadRequest("User with this email already exists.");
            }

            var passwordHash = passwordHasher.HashPassword(request.Password);
            var user = new User(Guid.NewGuid(), email, passwordHash, request.IsGlobalSuperAdmin);
            db.Users.Add(user);

            Tenant? tenant = null;
            if (!string.IsNullOrWhiteSpace(request.TenantName) && !string.IsNullOrWhiteSpace(request.Subdomain))
            {
                var subdomain = request.Subdomain.ToLowerInvariant().Trim();
                if (await db.Tenants.AnyAsync(t => t.Subdomain == subdomain))
                {
                    return Results.BadRequest("Subdomain is already taken.");
                }

                tenant = new Tenant(Guid.NewGuid(), request.TenantName, subdomain, request.CustomDomain);
                db.Tenants.Add(tenant);

                // Create User membership in the Tenant
                var tenantUser = new TenantUser(tenant.Id, user.Id, "Active");
                db.TenantUsers.Add(tenantUser);

                // Look up or create TenantAdmin role for this tenant
                var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == "TenantAdmin" && r.TenantId == tenant.Id);
                if (adminRole == null)
                {
                    adminRole = new Role(Guid.NewGuid(), "TenantAdmin", tenant.Id);
                    db.Roles.Add(adminRole);
                    
                    // Assign all system-wide permissions to the new TenantAdmin
                    var allPermissions = await db.Permissions.ToListAsync();
                    foreach (var perm in allPermissions)
                    {
                        db.RolePermissions.Add(new RolePermission(adminRole.Id, perm.Code));
                    }
                }

                // Map User to the Role in this Tenant
                db.UserRoles.Add(new UserRole(user.Id, adminRole.Id, tenant.Id));
            }

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                UserId = user.Id,
                Email = user.Email,
                TenantId = tenant?.Id,
                TenantName = tenant?.Name,
                Subdomain = tenant?.Subdomain
            });
        });

        // 2. Global Login (returns user-scoped token and tenant list)
        group.MapPost("/login", async (LoginRequest request, IdentityDbContext db, IPasswordHasher passwordHasher, IJwtTokenService tokenService) =>
        {
            var email = request.Email.ToLowerInvariant().Trim();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || !passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                return Results.Unauthorized();
            }

            // Get tenant memberships
            var memberships = await db.TenantUsers
                .Where(tu => tu.UserId == user.Id && tu.Status == "Active")
                .Select(tu => new TenantMembershipDto(
                    tu.TenantId,
                    tu.Tenant.Name,
                    tu.Tenant.Subdomain
                ))
                .ToListAsync();

            var userToken = tokenService.GenerateUserToken(user);

            return Results.Ok(new LoginResponse(
                user.Id,
                user.Email,
                user.IsGlobalSuperAdmin,
                userToken,
                memberships
            ));
        });

        // 3. Tenant Token Exchange (Exchange User JWT -> Tenant JWT)
        // Requires Authorize (Authentication header containing User JWT)
        group.MapPost("/token", [Authorize] async (TokenExchangeRequest request, HttpContext context, IdentityDbContext db, IJwtTokenService tokenService) =>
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
                return Results.BadRequest("Tenant not found.");
            }

            List<string> roles;
            List<string> permissions;

            if (user.IsGlobalSuperAdmin && membership == null)
            {
                // Global SuperAdmin accessing a tenant they aren't explicitly assigned to:
                // Grant temporary "SuperAdmin" roles with full permissions
                roles = new List<string> { "SuperAdmin" };
                permissions = await db.Permissions.Select(p => p.Code).ToListAsync();
            }
            else
            {
                // Fetch assigned roles for this tenant
                var roleEntities = await db.UserRoles
                    .Where(ur => ur.UserId == userId && ur.TenantId == request.TenantId)
                    .Select(ur => ur.Role)
                    .ToListAsync();

                roles = roleEntities.Select(r => r.Name).ToList();

                var roleIds = roleEntities.Select(r => r.Id).ToList();
                permissions = await db.RolePermissions
                    .Where(rp => roleIds.Contains(rp.RoleId))
                    .Select(rp => rp.PermissionCode)
                    .Distinct()
                    .ToListAsync();
            }

            var token = tokenService.GenerateTenantToken(user, tenant, roles, permissions);

            return Results.Ok(new TokenExchangeResponse(token, request.TenantId, tenant.Name, roles, permissions));
        });
    }
}

public record RegisterRequest(
    string Email, 
    string Password, 
    bool IsGlobalSuperAdmin = false,
    string? TenantName = null,
    string? Subdomain = null,
    string? CustomDomain = null,
    string? Plan = null
);

public record LoginRequest(string Email, string Password);

public record TenantMembershipDto(Guid TenantId, string TenantName, string Subdomain);

public record LoginResponse(
    Guid UserId, 
    string Email, 
    bool IsGlobalSuperAdmin, 
    string UserToken, 
    List<TenantMembershipDto> TenantMemberships
);

public record TokenExchangeRequest(Guid TenantId);

public record TokenExchangeResponse(
    string AccessToken, 
    Guid TenantId, 
    string TenantName, 
    List<string> Roles, 
    List<string> Permissions
);
