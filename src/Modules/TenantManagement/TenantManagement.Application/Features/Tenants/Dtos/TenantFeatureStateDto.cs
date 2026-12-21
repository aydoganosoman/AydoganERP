namespace TenantManagement.Application.Features.Tenants.Dtos;

public record TenantFeatureStateDto(
    string Key,
    string Name,
    string Description,
    bool IsEnabled,
    bool PlanDefault,
    bool IsOverridden);
