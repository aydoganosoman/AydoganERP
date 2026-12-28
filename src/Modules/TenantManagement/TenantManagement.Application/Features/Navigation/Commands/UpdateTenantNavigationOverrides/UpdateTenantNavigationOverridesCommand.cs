using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Navigation.Dtos;

namespace TenantManagement.Application.Features.Navigation.Commands.UpdateTenantNavigationOverrides;

public sealed record UpdateTenantNavigationOverridesCommand(
    Guid TenantId,
    IReadOnlyList<TenantNavigationOverrideInput> Overrides) : ICommand<IReadOnlyList<TenantNavigationOverrideDto>>;
