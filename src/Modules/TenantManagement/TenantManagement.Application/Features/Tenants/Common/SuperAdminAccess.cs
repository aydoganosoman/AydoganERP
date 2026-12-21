using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Common;

// Tenant administration is for the global SuperAdmin only. The endpoints require it; the handlers check it
// again so that no other caller of ISender can reach every tenant's data.
internal static class SuperAdminAccess
{
    public static void RequireSuperAdmin(this ICurrentUserService user)
    {
        if (!user.IsSuperAdmin)
        {
            throw new ForbiddenAccessException();
        }
    }

    public static async Task<Tenant> GetTenantAsync(
        this ITenantManagementDbContext db,
        Guid id,
        CancellationToken cancellationToken) =>
        await db.Tenants.Include(t => t.BillingProfile).FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw new NotFoundException(nameof(Tenant), id);
}
