using System;
using System.Linq;
using System.Threading.Tasks;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Infrastructure.Data;

namespace AydoganERP.WebAPI.Middleware;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        // 1. Resolve via JWT claims (If the user is authenticated with a tenant-scoped token)
        var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrEmpty(tenantIdClaim) && Guid.TryParse(tenantIdClaim, out var tenantIdJwt))
        {
            tenantContext.SetTenant(tenantIdJwt);
            await _next(context);
            return;
        }

        // 2. Resolve via custom header (useful for testing, integration, and development)
        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantIdStr) &&
            Guid.TryParse(tenantIdStr, out var tenantIdHeader))
        {
            tenantContext.SetTenant(tenantIdHeader);
            await _next(context);
            return;
        }

        // 2. Resolve via host (subdomain or custom domain)
        var host = context.Request.Host.Host;
        
        // Create a temporary scope to resolve MasterDbContext
        using (var scope = context.RequestServices.CreateScope())
        {
            var masterDb = scope.ServiceProvider.GetRequiredService<MasterDbContext>();
            
            // Try resolving by subdomain first
            var subdomain = GetSubdomain(host);
            if (!string.IsNullOrEmpty(subdomain))
            {
                var tenant = await masterDb.Tenants
                    .FirstOrDefaultAsync(t => t.Subdomain == subdomain && t.IsActive);
                
                if (tenant != null)
                {
                    tenantContext.SetTenant(tenant.Id);
                    await _next(context);
                    return;
                }
            }

            // Fallback: Try resolving by custom domain
            var tenantByCustomDomain = await masterDb.Tenants
                .FirstOrDefaultAsync(t => t.CustomDomain == host && t.IsActive);

            if (tenantByCustomDomain != null)
            {
                tenantContext.SetTenant(tenantByCustomDomain.Id);
                await _next(context);
                return;
            }
        }

        // Tenant is not resolved. We allow the request to proceed (for public endpoints, login, etc.)
        await _next(context);
    }

    private string? GetSubdomain(string host)
    {
        if (string.IsNullOrWhiteSpace(host) || host == "localhost" || System.Net.IPAddress.TryParse(host, out _))
        {
            return null;
        }

        var parts = host.Split('.');
        if (parts.Length > 2)
        {
            // For host like clientA.aydoganerp.local -> parts are ["clientA", "aydoganerp", "local"]
            return parts[0].ToLowerInvariant();
        }

        return null;
    }
}
