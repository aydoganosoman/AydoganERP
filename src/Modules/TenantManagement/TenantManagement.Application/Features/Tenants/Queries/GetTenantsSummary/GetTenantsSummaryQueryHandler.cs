using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Application.Features.Tenants.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Tenants.Queries.GetTenantsSummary;

public class GetTenantsSummaryQueryHandler : IQueryHandler<GetTenantsSummaryQuery, TenantKpiSummaryDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public GetTenantsSummaryQueryHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantKpiSummaryDto> Handle(GetTenantsSummaryQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenants = await _db.Tenants.AsNoTracking()
            .Include(t => t.BillingProfile)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        int active = 0, trial = 0, grace = 0, expiringSoon = 0, expired = 0, suspended = 0, missingBilling = 0;

        foreach (var t in tenants)
        {
            var effective = t.GetEffectiveLicenseStatus(now);
            switch (effective)
            {
                case LicenseStatus.Active: active++; break;
                case LicenseStatus.Trial: trial++; break;
                case LicenseStatus.GracePeriod: grace++; break;
                case LicenseStatus.Expired: expired++; break;
                case LicenseStatus.Suspended: suspended++; break;
            }

            if (effective is LicenseStatus.Active or LicenseStatus.Trial or LicenseStatus.GracePeriod)
            {
                var remaining = t.RemainingDays(now);
                if (remaining.HasValue && remaining.Value <= 30)
                {
                    expiringSoon++;
                }
            }

            if (t.BillingProfile is null || !t.BillingProfile.IsComplete)
            {
                missingBilling++;
            }
        }

        return new TenantKpiSummaryDto(tenants.Count, active, trial, grace, expiringSoon, expired, suspended, missingBilling);
    }
}
