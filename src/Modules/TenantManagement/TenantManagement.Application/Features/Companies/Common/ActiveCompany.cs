using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Companies.Common;

internal static class ActiveCompany
{
    /// <summary>Company settings always belong to the company in the caller's token.</summary>
    public static async Task<Company> GetAsync(
        ITenantManagementDbContext db,
        ITenantContext context,
        CancellationToken cancellationToken)
    {
        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();

        return await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), companyId);
    }

    public static async Task<Company> GetReadOnlyAsync(
        ITenantManagementDbContext db,
        ITenantContext context,
        CancellationToken cancellationToken)
    {
        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();

        return await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == companyId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), companyId);
    }
}
