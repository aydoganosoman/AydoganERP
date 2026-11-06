using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Identity.Infrastructure.Services;
using Xunit;

namespace AydoganERP.Tests;

public class RbacTests
{
    [Fact]
    public void PasswordHasher_Correctly_Hashes_And_Verifies_Passwords()
    {
        // Arrange
        var hasher = new BCryptPasswordHasher();
        var password = "SuperSecretPassword123!";

        // Act
        var hash = hasher.HashPassword(password);
        var isMatch = hasher.VerifyPassword(password, hash);
        var isMismatch = hasher.VerifyPassword("WrongPassword!", hash);

        // Assert
        Assert.NotEmpty(hash);
        Assert.NotEqual(password, hash);
        Assert.True(isMatch);
        Assert.False(isMismatch);
    }

    [Fact]
    public async Task CrossTenant_RoleResolution_Works_Correctly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(databaseName: "RbacTests_CrossTenant")
            .Options;

        var userId = Guid.NewGuid();
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();

        var tenantARoleId = Guid.NewGuid();
        var tenantBRoleId = Guid.NewGuid();

        // Seed Users, Tenants, Roles and UserRoles
        using (var db = new IdentityDbContext(options))
        {
            var user = new User(userId, "ahmet@mail.com", "dummyhash");
            var tenantA = new Tenant(tenantAId, "A Firm", "afirm", null, true);
            var tenantB = new Tenant(tenantBId, "B Firm", "bfirm", null, true);

            db.Users.Add(user);
            db.Tenants.Add(tenantA);
            db.Tenants.Add(tenantB);

            // Add Roles
            var adminRole = new Role(tenantARoleId, "TenantAdmin", tenantAId);
            var viewerRole = new Role(tenantBRoleId, "Viewer", tenantBId);
            db.Roles.Add(adminRole);
            db.Roles.Add(viewerRole);

            // Add memberships
            db.TenantUsers.Add(new TenantUser(tenantAId, userId));
            db.TenantUsers.Add(new TenantUser(tenantBId, userId));

            // Assign Roles per Tenant
            db.UserRoles.Add(new UserRole(userId, adminRole.Id, tenantAId));
            db.UserRoles.Add(new UserRole(userId, viewerRole.Id, tenantBId));

            await db.SaveChangesAsync();
        }

        // Act & Assert: Verify roles resolved for Tenant A
        using (var db = new IdentityDbContext(options))
        {
            var rolesForTenantA = await db.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantAId)
                .Select(ur => ur.Role.Name)
                .ToListAsync();

            Assert.Single(rolesForTenantA);
            Assert.Equal("TenantAdmin", rolesForTenantA[0]);
        }

        // Act & Assert: Verify roles resolved for Tenant B
        using (var db = new IdentityDbContext(options))
        {
            var rolesForTenantB = await db.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantBId)
                .Select(ur => ur.Role.Name)
                .ToListAsync();

            Assert.Single(rolesForTenantB);
            Assert.Equal("Viewer", rolesForTenantB[0]);
        }
    }

    [Fact]
    public void JwtTokenService_Generates_CorrectClaims_For_Tenant()
    {
        // Arrange
        var inMemoryConfig = new Dictionary<string, string?>
        {
            { "Jwt:Secret", "this_is_a_very_long_test_secret_key_987654321!" },
            { "Jwt:Issuer", "TestIssuer" },
            { "Jwt:Audience", "TestAudience" },
            { "Jwt:ExpiryMinutes", "30" }
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemoryConfig)
            .Build();

        var tokenService = new JwtTokenService(configuration);

        var user = new User(Guid.NewGuid(), "ahmet@mail.com", "dummyhash");
        var tenant = new Tenant(Guid.NewGuid(), "A Firm", "afirm", null, true);
        var roles = new List<string> { "TenantAdmin" };
        var permissions = new List<string> { "product.create", "product.read" };

        // Act
        var token = tokenService.GenerateTenantToken(user, tenant, roles, permissions);

        // Assert
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        Assert.Equal("TestIssuer", jwtToken.Issuer);
        Assert.Equal("TestAudience", jwtToken.Audiences.First());

        var emailClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value;
        Assert.Equal("ahmet@mail.com", emailClaim);

        var tenantIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "tenant_id")?.Value;
        Assert.Equal(tenant.Id.ToString(), tenantIdClaim);

        var roleClaims = jwtToken.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
        Assert.Single(roleClaims);
        Assert.Equal("TenantAdmin", roleClaims[0]);

        var permissionClaims = jwtToken.Claims.Where(c => c.Type == "permission").Select(c => c.Value).ToList();
        Assert.Equal(2, permissionClaims.Count);
        Assert.Contains("product.create", permissionClaims);
        Assert.Contains("product.read", permissionClaims);
    }
}
