using Microsoft.AspNetCore.Builder;

namespace BuildingBlocks.Infrastructure.Security;

public static class EndpointAuthorizationExtensions
{
    public const string PermissionClaimType = "permission";
    public const string SuperAdminClaimType = "is_global_superadmin";

    /// <summary>Permissions from tenant-wide roles only; they authorize tenant-level and cross-company actions.</summary>
    public const string TenantPermissionClaimType = "tenant_permission";

    /// <summary>Requires a tenant token that carries the given permission claim.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireAuthorization(policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim(PermissionClaimType, permission));
    }

    /// <summary>Requires a tenant token that carries at least one of the given permission claims.</summary>
    public static TBuilder RequireAnyPermission<TBuilder>(this TBuilder builder, params string[] permissions)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireAuthorization(policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim(PermissionClaimType, permissions));
    }

    /// <summary>Requires a token issued to a global SuperAdmin.</summary>
    public static TBuilder RequireSuperAdmin<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.RequireAuthorization(policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim(SuperAdminClaimType, "true"));
    }
}
