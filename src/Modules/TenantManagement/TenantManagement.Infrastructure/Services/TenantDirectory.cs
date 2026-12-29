using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Common.Storage;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Infrastructure.Services;

public class TenantDirectory : ITenantDirectory, ITenantStorageQuotaProvider, ITenantFeatureChecker
{
    private readonly MasterDbContext _db;

    public TenantDirectory(MasterDbContext db)
    {
        _db = db;
    }

    public async Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var access = await GetLicenseAccessAsync(tenantId, cancellationToken);
        return access?.IsAllowed == true;
    }

    public async Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null) return null;

        var now = DateTime.UtcNow;
        var effective = tenant.GetEffectiveLicenseStatus(now);
        var remaining = tenant.RemainingDays(now);

        if (effective == LicenseStatus.Suspended)
        {
            var reason = string.IsNullOrWhiteSpace(tenant.SuspensionReason)
                ? "Bu kiracı askıya alınmış. Lütfen sistem yöneticisiyle iletişime geçin."
                : $"Bu kiracı askıya alınmış: {tenant.SuspensionReason}";
            return new TenantLicenseAccess(false, effective.ToString(), "tenant_suspended", reason,
                tenant.LicenseEndsAt, tenant.TrialEndsAt, remaining);
        }

        if (effective == LicenseStatus.Expired)
        {
            return new TenantLicenseAccess(false, effective.ToString(), "tenant_license_expired",
                "Bu kiracının lisans süresi dolmuş. Lütfen lisans yenileme için sistem yöneticisiyle iletişime geçin.",
                tenant.LicenseEndsAt, tenant.TrialEndsAt, remaining);
        }

        return new TenantLicenseAccess(true, effective.ToString(), null, null,
            tenant.LicenseEndsAt, tenant.TrialEndsAt, remaining);
    }

    public async Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        return tenant?.UserLimit;
    }

    public async Task<int?> GetCompanyLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        return tenant?.CompanyLimit;
    }

    public async Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        return tenant?.StorageQuotaMb;
    }

    public async Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        return tenant?.MonthlyEInvoiceLimit;
    }

    public async Task<bool> IsFeatureEnabledAsync(Guid tenantId, string featureKey, CancellationToken cancellationToken = default)
    {
        var normalized = featureKey.Trim().ToLowerInvariant();
        var overrideRow = await _db.TenantFeatures.AsNoTracking()
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.FeatureKey == normalized, cancellationToken);
        if (overrideRow is not null)
        {
            return overrideRow.IsEnabled;
        }

        var plan = await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => t.Plan)
            .FirstOrDefaultAsync(cancellationToken);
        if (plan is null) return false;

        var def = FeatureCatalog.Find(normalized);
        return def?.IsDefaultForPlan(plan) ?? true;
    }

    public async Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var plan = await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => t.Plan)
            .FirstOrDefaultAsync(cancellationToken);
        if (plan is null) return [];

        var overrides = await _db.TenantFeatures.AsNoTracking()
            .Where(f => f.TenantId == tenantId)
            .ToDictionaryAsync(f => f.FeatureKey, f => f.IsEnabled, StringComparer.OrdinalIgnoreCase, cancellationToken);

        return FeatureCatalog.All
            .Where(f => overrides.TryGetValue(f.Key, out var enabled) ? enabled : f.IsDefaultForPlan(plan))
            .Select(f => f.Key)
            .ToList();
    }

    public async Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && c.Status == CompanyStatus.Active)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .Select(c => new CompanyInfo(c.Id, c.Name, c.IsDefault))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TenantCompanyRef>> GetAllActiveCompaniesAsync(CancellationToken cancellationToken = default)
    {
        return await (
                from c in _db.Companies.AsNoTracking()
                join t in _db.Tenants.AsNoTracking() on c.TenantId equals t.Id
                where c.Status == CompanyStatus.Active && t.IsActive
                orderby c.TenantId, c.Id
                select new TenantCompanyRef(c.TenantId, c.Id))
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
