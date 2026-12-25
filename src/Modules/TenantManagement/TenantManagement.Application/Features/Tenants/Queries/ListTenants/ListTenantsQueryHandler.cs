using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Application.Features.Tenants.Dtos;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Tenants.Queries.ListTenants;

public class ListTenantsQueryHandler : IQueryHandler<ListTenantsQuery, PagedResult<TenantSummaryDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantMemberDirectory _members;
    private readonly ICurrentUserService _user;

    public ListTenantsQueryHandler(ITenantManagementDbContext db, ITenantMemberDirectory members, ICurrentUserService user)
    {
        _db = db;
        _members = members;
        _user = user;
    }

    public async Task<PagedResult<TenantSummaryDto>> Handle(ListTenantsQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var query = _db.Tenants.AsNoTracking().Include(t => t.BillingProfile).AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(term)
                || t.Subdomain.Contains(term)
                || (t.CustomDomain != null && t.CustomDomain.Contains(term))
                || (t.BillingProfile != null && t.BillingProfile.LegalTitle.ToLower().Contains(term))
                || (t.BillingProfile != null && t.BillingProfile.TaxNumber != null && t.BillingProfile.TaxNumber.Contains(term)));
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(t => t.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Plan))
        {
            query = query.Where(t => t.Plan == request.Plan);
        }

        var allMatching = await query.ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;

        IEnumerable<Tenant> filtered = allMatching;

        if (!string.IsNullOrWhiteSpace(request.LicenseStatus)
            && Enum.TryParse<LicenseStatus>(request.LicenseStatus, ignoreCase: true, out var statusFilter))
        {
            filtered = filtered.Where(t => t.GetEffectiveLicenseStatus(now) == statusFilter);
        }

        if (request.ExpiringWithinDays.HasValue)
        {
            var days = request.ExpiringWithinDays.Value;
            filtered = filtered.Where(t =>
            {
                var eff = t.GetEffectiveLicenseStatus(now);
                if (eff is not (LicenseStatus.Active or LicenseStatus.Trial or LicenseStatus.GracePeriod)) return false;
                var rem = t.RemainingDays(now);
                return rem.HasValue && rem.Value <= days;
            });
        }

        if (request.MissingBillingInfo.HasValue)
        {
            filtered = request.MissingBillingInfo.Value
                ? filtered.Where(t => t.BillingProfile is null || !t.BillingProfile.IsComplete)
                : filtered.Where(t => t.BillingProfile is { IsComplete: true });
        }

        var filteredList = filtered.ToList();
        var total = filteredList.Count;

        var tenantIds = filteredList.Select(t => t.Id).ToList();
        var companyCounts = await _db.Companies.AsNoTracking()
            .Where(c => tenantIds.Contains(c.TenantId))
            .GroupBy(c => c.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        var userCounts = await _members.CountMembersAsync(tenantIds, cancellationToken);

        var projected = filteredList.Select(t => new TenantSummaryDto(
            t.Id,
            t.Name,
            t.Subdomain,
            t.CustomDomain,
            t.Plan,
            t.IsActive,
            t.GetEffectiveLicenseStatus(now).ToString(),
            t.LicenseEndsAt,
            t.TrialEndsAt,
            t.RemainingDays(now),
            t.CreatedAt,
            userCounts.GetValueOrDefault(t.Id),
            companyCounts.GetValueOrDefault(t.Id),
            t.UserLimit,
            t.CompanyLimit,
            t.BillingProfile?.LegalTitle,
            t.BillingProfile?.TaxNumber,
            t.BillingProfile?.IsComplete ?? false));

        var sorted = (request.SortBy?.ToLowerInvariant(), request.SortDesc) switch
        {
            ("name", false) => projected.OrderBy(t => t.Name),
            ("name", true) => projected.OrderByDescending(t => t.Name),
            ("licenseendsat", false) => projected.OrderBy(t => t.RemainingDays ?? int.MaxValue).ThenBy(t => t.Name),
            ("licenseendsat", true) => projected.OrderByDescending(t => t.RemainingDays ?? int.MinValue).ThenBy(t => t.Name),
            ("usercount", false) => projected.OrderBy(t => t.UserCount).ThenBy(t => t.Name),
            ("usercount", true) => projected.OrderByDescending(t => t.UserCount).ThenBy(t => t.Name),
            (_, false) => projected.OrderBy(t => t.CreatedAt).ThenBy(t => t.Name),
            _ => projected.OrderByDescending(t => t.CreatedAt).ThenBy(t => t.Name)
        };

        var items = sorted
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new PagedResult<TenantSummaryDto>(items, request.Page, request.PageSize, total);
    }
}
