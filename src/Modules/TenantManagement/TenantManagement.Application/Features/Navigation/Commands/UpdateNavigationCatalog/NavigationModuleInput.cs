namespace TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;

public sealed record NavigationModuleInput(
    string Key,
    string GroupKey,
    string Name,
    string? Route = null,
    string? Icon = null,
    int DisplayOrder = 0,
    bool IsVisible = true,
    string? RequiredFeatureKey = null,
    string? RequiredPermission = null);
