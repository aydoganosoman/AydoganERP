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

    public async Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Status == CompanyStatus.Active)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .Select(c => new CompanyInfo(c.Id, c.Name, c.IsDefault))
            .ToListAsync(cancellationToken);
    }
}
