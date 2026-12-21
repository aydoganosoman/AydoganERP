using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Tenants.Dtos;

namespace TenantManagement.Application.Features.Tenants.Queries.GetTenantsSummary;

public record GetTenantsSummaryQuery : IQuery<TenantKpiSummaryDto>;
