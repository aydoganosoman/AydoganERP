using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Tenants.Dtos;

namespace TenantManagement.Application.Features.Tenants.Commands.SetTenantFeature;

/// <summary>Overrides a feature for a tenant; IsEnabled = null removes the override and reverts to the plan default.</summary>
public record SetTenantFeatureCommand(Guid TenantId, string FeatureKey, bool? IsEnabled) : ICommand<TenantFeatureStateDto>;
