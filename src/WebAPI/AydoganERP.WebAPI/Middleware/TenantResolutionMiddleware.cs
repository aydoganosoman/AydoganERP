using System;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.AspNetCore.Http;

namespace AydoganERP.WebAPI.Middleware;

/// <summary>
/// Seeds the tenant and company from the signed tenant token. The JWT claims are the only
/// authoritative source: headers and hostnames are client-controlled and prove no membership.
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
        if (Guid.TryParse(tenantIdClaim, out var tenantId))
        {
            tenantContext.SetTenant(tenantId);

            if (Guid.TryParse(context.User.FindFirst("company_id")?.Value, out var companyId))
            {
                tenantContext.SetCompany(companyId);
            }
        }

        await _next(context);
    }
}
