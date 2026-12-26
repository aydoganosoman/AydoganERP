using Identity.Domain.Entities;

namespace Identity.Application.Abstractions;

public interface IJwtTokenService
{
    TimeSpan UserTokenLifetime { get; }
    TimeSpan TenantTokenLifetime { get; }
    TimeSpan RefreshTokenLifetime { get; }

    string GenerateUserToken(User user);
    string GenerateTenantToken(
        User user,
        Tenant tenant,
        List<string> roles,
        List<string> permissions,
        Guid? companyId = null,
        IEnumerable<string>? tenantPermissions = null,
        Guid? branchId = null,
        bool isAllBranchesScope = false,
        bool canAccessAllBranches = false);
}
