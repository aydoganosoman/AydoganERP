using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public TimeSpan UserTokenLifetime =>
        TimeSpan.FromMinutes(Math.Max(1, _configuration.GetValue("Jwt:UserTokenExpiryMinutes", 60)));

    public TimeSpan TenantTokenLifetime =>
        TimeSpan.FromMinutes(Math.Max(1, _configuration.GetValue("Jwt:ExpiryMinutes", 60)));

    public TimeSpan RefreshTokenLifetime =>
        TimeSpan.FromDays(Math.Max(1, _configuration.GetValue("Jwt:RefreshTokenExpiryDays", 14)));

    public string GenerateUserToken(User user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("is_global_superadmin", user.IsGlobalSuperAdmin.ToString().ToLowerInvariant())
        };

        return CreateToken(claims, UserTokenLifetime);
    }

    public string GenerateTenantToken(
        User user,
        Tenant tenant,
        List<string> roles,
        List<string> permissions,
        Guid? companyId = null,
        IEnumerable<string>? tenantPermissions = null,
        Guid? branchId = null,
        bool isAllBranchesScope = false,
        bool canAccessAllBranches = false)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("tenant_id", tenant.Id.ToString()),
            new("is_global_superadmin", user.IsGlobalSuperAdmin.ToString().ToLowerInvariant())
        };

        if (companyId.HasValue)
        {
            claims.Add(new Claim("company_id", companyId.Value.ToString()));
        }

        if (isAllBranchesScope)
        {
            claims.Add(new Claim("branch_scope", "all"));
        }
        else if (branchId.HasValue)
        {
            claims.Add(new Claim("branch_scope", "branch"));
            claims.Add(new Claim("branch_id", branchId.Value.ToString()));
        }

        if (canAccessAllBranches)
        {
            claims.Add(new Claim("can_access_all_branches", "true"));
        }

        // Add Role claims (standard ASP.NET Core Roles claim type)
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        // Add Permission claims
        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        foreach (var permission in tenantPermissions ?? Enumerable.Empty<string>())
        {
            claims.Add(new Claim("tenant_permission", permission));
        }

        return CreateToken(claims, TenantTokenLifetime);
    }

    private string CreateToken(List<Claim> claims, TimeSpan lifetime)
    {
        var secretKey = _configuration["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is not configured.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var issuer = _configuration["Jwt:Issuer"] ?? "AydoganERP";
        var audience = _configuration["Jwt:Audience"] ?? "AydoganERP.Client";

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(lifetime),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
