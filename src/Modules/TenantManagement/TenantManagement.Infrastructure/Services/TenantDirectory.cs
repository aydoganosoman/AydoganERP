using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Services;

public class TenantDirectory : ITenantDirectory
{
    private readonly MasterDbContext _db;

    public TenantDirectory(MasterDbContext db)
    {
        _db = db;
    }

    public Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default) =>
        _db.Tenants.AsNoTracking().AnyAsync(t => t.Id == tenantId && t.IsActive, cancellationToken);

    public async Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        return tenant?.UserLimit;
    }

    public async Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Status == CompanyStatus.Active)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .Select(c => new CompanyInfo(c.Id, c.Name, c.IsDefault))
            .ToListAsync(cancellationToken);
    }

    public Task<CompanyProfile?> GetCompanyProfileAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default)
    {
        return _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Id == companyId)
            .Select(c => new CompanyProfile(c.Id, c.Name, c.TaxNumber, c.TaxOffice, c.CityId, c.DistrictId, c.AddressLine,
                c.Email, c.Phone, c.Website, c.MersisNo, c.TradeRegisterNo))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
