using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Companies.Common;

internal static class CompanyAccess
{
    public static Guid RequireTenant(this ITenantContext context) =>
        context.TenantId ?? throw new ForbiddenAccessException();

    /// <summary>master.companies has no RLS, so every lookup must name the current tenant.</summary>
    public static async Task<Company> GetOwnedAsync(
        this ITenantManagementDbContext db,
        ITenantContext context,
        Guid id,
        CancellationToken cancellationToken)
    {
        var tenantId = context.RequireTenant();
        return await db.Companies.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), id);
    }

    public static async Task<Company> GetOwnedReadOnlyAsync(
        this ITenantManagementDbContext db,
        ITenantContext context,
        Guid id,
        CancellationToken cancellationToken)
    {
        var tenantId = context.RequireTenant();
        return await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), id);
    }

    /// <summary>
    /// The token's permissions belong to its active company. Acting on any other company of the
    /// tenant needs the same permission from a tenant-wide role.
    /// </summary>
    public static void RequireAuthorityOver(this ICurrentUserService user, ITenantContext context, Guid companyId, string permission)
    {
        if (context.CompanyId != companyId && !user.HasTenantPermission(permission))
        {
            throw new ForbiddenAccessException();
        }
    }

    public static void Apply(this Company company, ICompanyDetails d) => company.UpdateDetails(
        d.CompanyType, d.ShortName, d.TradeRegisterNo, d.TradeRegisterTitle, d.MersisNo, d.TapdkNo, d.HeadquartersAddress,
        d.Currency, d.Capital, d.EstablishmentDate, d.TaxNumber, d.TaxOffice, d.Email, d.Phone, d.Fax, d.Website,
        d.CityId, d.DistrictId, d.AddressLine);
}
