namespace TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;

public sealed record NavigationGroupInput(
    string Key,
    string Name,
    string? Icon = null,
    int DisplayOrder = 0,
    bool IsVisible = true);
