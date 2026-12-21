using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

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

    /// <summary>Requires the active tenant to have the given licensed module/feature enabled. SuperAdmin bypasses.</summary>
    public static TBuilder RequireFeature<TBuilder>(this TBuilder builder, string featureKey)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            if (context.HttpContext.User.HasClaim(SuperAdminClaimType, "true"))
            {
                return await next(context);
            }

            var tenantContext = context.HttpContext.RequestServices.GetService<ITenantContext>();
            var checker = context.HttpContext.RequestServices.GetService<ITenantFeatureChecker>();

            if (tenantContext?.TenantId is { } tenantId && checker is not null)
            {
                var enabled = await checker.IsFeatureEnabledAsync(tenantId, featureKey, context.HttpContext.RequestAborted);
                if (!enabled)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Bu modül mevcut lisans planınızda aktif değil.",
                        extensions: new Dictionary<string, object?>
                        {
                            ["code"] = "feature_not_licensed",
                            ["feature"] = featureKey
                        });
                }
            }

            return await next(context);
        });
    }
}
