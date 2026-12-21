using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Tenants.Dtos;

namespace TenantManagement.Application.Features.Tenants.Queries.GetTenant;

public record GetTenantQuery(Guid Id) : IQuery<TenantDetailDto>;
