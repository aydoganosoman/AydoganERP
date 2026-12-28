using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Navigation.Dtos;

namespace TenantManagement.Application.Features.Navigation.Queries.GetTenantNavigationOverrides;

public sealed record GetTenantNavigationOverridesQuery(Guid TenantId)
    : IQuery<IReadOnlyList<TenantNavigationOverrideDto>>;
