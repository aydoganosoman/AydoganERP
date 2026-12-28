namespace TenantManagement.Application.Features.Navigation.Commands.UpdateTenantNavigationOverrides;

public sealed record TenantNavigationOverrideInput(
    string ModuleKey,
    bool? IsVisible = null,
    int? DisplayOrder = null,
    string? GroupKey = null);
