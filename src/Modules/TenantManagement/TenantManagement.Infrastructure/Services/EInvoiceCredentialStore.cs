using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Services;

public class EInvoiceCredentialStore : IEInvoiceCredentialStore
{
    private readonly MasterDbContext _db;
    private readonly ISecretProtector _protector;

    public EInvoiceCredentialStore(MasterDbContext db, ISecretProtector protector)
    {
        _db = db;
        _protector = protector;
    }

    public async Task<EInvoiceCredentials?> GetActiveAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default)
    {
        var settings = await _db.EInvoiceSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.CompanyId == companyId && s.IsActive, cancellationToken);

        if (settings == null)
        {
            return null;
        }

        var password = _protector.Unprotect(settings.EncryptedPassword, CompanyEInvoiceSettings.PasswordPurpose(companyId));
        return new EInvoiceCredentials(settings.Provider.ToString().ToLowerInvariant(), settings.Username, password,
            settings.ConnectorGuid, settings.IsTestMode);
    }

    public async Task<IReadOnlyList<(Guid TenantId, Guid CompanyId)>> ListActiveCompaniesAsync(CancellationToken cancellationToken = default)
    {
        var companies = await _db.EInvoiceSettings.AsNoTracking()
            .Where(s => s.IsActive)
            .Select(s => new { s.TenantId, s.CompanyId })
            .ToListAsync(cancellationToken);
        return companies.Select(c => (c.TenantId, c.CompanyId)).ToList();
    }
}
