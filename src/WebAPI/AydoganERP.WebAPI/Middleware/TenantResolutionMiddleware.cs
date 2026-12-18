using System;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Security;
using Identity.Endpoints.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TenantManagement.Contracts;

namespace AydoganERP.WebAPI.Middleware;

/// <summary>
/// Seeds the tenant and company from the signed tenant token. The JWT claims are the only
/// authoritative source: headers and hostnames are client-controlled and prove no membership.
/// A token issued before its tenant was suspended stops working at once, except for the global SuperAdmin.
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, ITenantDirectory directory)
    {
        var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
        if (Guid.TryParse(tenantIdClaim, out var tenantId))
        {
            var isSuperAdmin = context.User.HasClaim(EndpointAuthorizationExtensions.SuperAdminClaimType, "true");
            if (!isSuperAdmin && !await directory.IsTenantActiveAsync(tenantId, context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                var problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = TenantSuspended.Message };
                problem.Extensions[TenantSuspended.CodeKey] = TenantSuspended.Code;
                await context.Response.WriteAsJsonAsync(problem,
                    typeof(ProblemDetails), options: null, "application/problem+json", context.RequestAborted);
                return;
            }

            tenantContext.SetTenant(tenantId);

            if (Guid.TryParse(context.User.FindFirst("company_id")?.Value, out var companyId))
            {
                tenantContext.SetCompany(companyId);
            }
        }

        await _next(context);
    }
}
