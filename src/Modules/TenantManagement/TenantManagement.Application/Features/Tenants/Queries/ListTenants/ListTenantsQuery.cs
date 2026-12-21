using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Tenants.Dtos;

namespace TenantManagement.Application.Features.Tenants.Queries.ListTenants;

public record ListTenantsQuery(
    string? Search = null,
    bool? IsActive = null,
    string? Plan = null,
    string? LicenseStatus = null,
    int? ExpiringWithinDays = null,
    bool? MissingBillingInfo = null,
    string? SortBy = null,
    bool SortDesc = true,
    int Page = 1,
    int PageSize = 20)
    : IQuery<PagedResult<TenantSummaryDto>>;
