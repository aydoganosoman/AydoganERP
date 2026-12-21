using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Application.Features.Tenants.Dtos;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Queries.GetTenant;

public class GetTenantQueryHandler : IQueryHandler<GetTenantQuery, TenantDetailDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantMemberDirectory _members;
    private readonly ICurrentUserService _user;
    private readonly IFileStorageService? _storage;
    private readonly ITenantEInvoiceUsageReader? _einvoiceUsage;

    public GetTenantQueryHandler(
        ITenantManagementDbContext db,
        ITenantMemberDirectory members,
        ICurrentUserService user,
        IFileStorageService? storage = null,
        ITenantEInvoiceUsageReader? einvoiceUsage = null)
    {
        _db = db;
        _members = members;
        _user = user;
        _storage = storage;
        _einvoiceUsage = einvoiceUsage;
    }

    public async Task<TenantDetailDto> Handle(GetTenantQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.Tenants.AsNoTracking()
            .Include(t => t.BillingProfile)
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Tenant), request.Id);

        var companies = await _db.Companies.AsNoTracking()
            .Where(c => c.TenantId == tenant.Id)
            .OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name)
            .Select(c => new TenantCompanyDto(c.Id, c.Name, c.IsDefault, c.Status, c.TaxNumber))
            .ToListAsync(cancellationToken);

        var users = await _members.GetMembersAsync(tenant.Id, cancellationToken);
        var invitations = await _members.GetPendingInvitationsAsync(tenant.Id, cancellationToken);

        long usedStorageBytes = 0;
        if (_storage is not null)
        {
            try
            {
                usedStorageBytes = await _storage.GetTenantUsageBytesAsync(tenant.Id, cancellationToken);
            }
            catch
            {
                // Storage service unavailability should not block tenant administration.
            }
        }

        int currentMonthEInvoices = 0;
        if (_einvoiceUsage is not null)
        {
            try
            {
                currentMonthEInvoices = await _einvoiceUsage.GetCurrentMonthSubmissionCountAsync(tenant.Id, cancellationToken);
            }
            catch
            {
                // Non-blocking usage metric.
            }
        }

        var quotas = new TenantQuotasDto(
            tenant.UserLimit,
            tenant.UserLimitOverride,
            tenant.CompanyLimit,
            tenant.CompanyLimitOverride,
            tenant.StorageQuotaMb,
            tenant.StorageQuotaMbOverride,
            tenant.MonthlyEInvoiceLimit,
            tenant.MonthlyEInvoiceLimitOverride,
            usedStorageBytes,
            currentMonthEInvoices);

        var featureOverrides = await _db.TenantFeatures.AsNoTracking()
            .Where(f => f.TenantId == tenant.Id)
            .ToDictionaryAsync(f => f.FeatureKey, f => f.IsEnabled, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var features = FeatureCatalog.All.Select(def =>
        {
            var planDefault = def.IsDefaultForPlan(tenant.Plan);
            var hasOverride = featureOverrides.TryGetValue(def.Key, out var overrideVal);
            return new TenantFeatureStateDto(
                def.Key,
                def.Name,
                def.Description,
                hasOverride ? overrideVal : planDefault,
                planDefault,
                hasOverride);
        }).ToList();

        var now = DateTime.UtcNow;
        return new TenantDetailDto(
            tenant.Id,
            tenant.Name,
            tenant.Subdomain,
            tenant.CustomDomain,
            tenant.Plan,
            tenant.IsActive,
            tenant.LicenseStatus,
            tenant.GetEffectiveLicenseStatus(now).ToString(),
            tenant.LicenseStartsAt,
            tenant.LicenseEndsAt,
            tenant.TrialEndsAt,
            tenant.GracePeriodDays,
            tenant.RemainingDays(now),
            tenant.SuspensionReason,
            tenant.CreatedAt,
            tenant.UserLimit,
            tenant.UserLimitOverride,
            quotas,
            features,
            tenant.BillingProfile is not null ? TenantBillingProfileDto.From(tenant.BillingProfile) : null,
            companies,
            users,
            invitations);
    }
}
