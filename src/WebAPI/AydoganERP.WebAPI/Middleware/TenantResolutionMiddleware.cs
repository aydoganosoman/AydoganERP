using System;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Security;
using Identity.Application.Common;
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
            if (!isSuperAdmin)
            {
                var access = await directory.GetLicenseAccessAsync(tenantId, context.RequestAborted);
                if (access is null || !access.IsAllowed)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    var problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = access?.DenialMessage ?? TenantSuspended.Message
                    };
                    problem.Extensions[TenantSuspended.CodeKey] = access?.DenialCode ?? TenantSuspended.Code;
                    await context.Response.WriteAsJsonAsync(problem,
                        typeof(ProblemDetails), options: null, "application/problem+json", context.RequestAborted);
                    return;
                }
            }

            tenantContext.SetTenant(tenantId);

            if (Guid.TryParse(context.User.FindFirst("company_id")?.Value, out var companyId))
            {
                tenantContext.SetCompany(companyId);

                var branchScope = context.User.FindFirst("branch_scope")?.Value;
                var branchIdClaim = context.User.FindFirst("branch_id")?.Value;
                if (string.Equals(branchScope, "all", StringComparison.Ordinal))
                {
                    tenantContext.SetAllBranchesScope();
                }
                else if (Guid.TryParse(branchIdClaim, out var branchId))
                {
                    tenantContext.SetBranch(branchId);
                }
                else
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    var problem = new ProblemDetails
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Title = "Oturumunuzda şube bağlamı eksik. Lütfen yeniden token alın."
                    };
                    problem.Extensions["code"] = "branch_context_missing";
                    await context.Response.WriteAsJsonAsync(problem,
                        typeof(ProblemDetails), options: null, "application/problem+json", context.RequestAborted);
                    return;
                }
            }
        }

        await _next(context);
    }
}
