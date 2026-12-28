using BuildingBlocks.Application.OpenApi;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Dtos;

public sealed record NavigationGroupDto(
    string Key,
    string Name,
    string? Icon,
    [property: ApiField(Sortable = true)] int DisplayOrder,
    [property: ApiField(Filterable = true)] bool IsVisible,
    DateTime UpdatedAt,
    string? UpdatedBy)
{
    public static NavigationGroupDto From(NavigationGroup g) =>
        new(g.Key, g.Name, g.Icon, g.DisplayOrder, g.IsVisible, g.UpdatedAt, g.UpdatedBy);
}

public sealed record NavigationModuleDto(
    string Key,
    [property: ApiField(Filterable = true)] string GroupKey,
    string Name,
    string? Route,
    string? Icon,
    [property: ApiField(Sortable = true)] int DisplayOrder,
    [property: ApiField(Filterable = true)] bool IsVisible,
    string? RequiredFeatureKey,
    string? RequiredPermission,
    DateTime UpdatedAt,
    string? UpdatedBy)
{
    public static NavigationModuleDto From(NavigationModule m) =>
        new(m.Key, m.GroupKey, m.Name, m.Route, m.Icon, m.DisplayOrder, m.IsVisible,
            m.RequiredFeatureKey, m.RequiredPermission, m.UpdatedAt, m.UpdatedBy);
}

public sealed record NavigationCatalogDto(
    IReadOnlyList<NavigationGroupDto> Groups,
    IReadOnlyList<NavigationModuleDto> Modules);

public sealed record TenantNavigationOverrideDto(
    Guid TenantId,
    string ModuleKey,
    bool? IsVisible,
    int? DisplayOrder,
    string? GroupKey,
    DateTime UpdatedAt,
    string? UpdatedBy)
{
    public static TenantNavigationOverrideDto From(TenantNavigationOverride o) =>
        new(o.TenantId, o.ModuleKey, o.IsVisible, o.DisplayOrder, o.GroupKey, o.UpdatedAt, o.UpdatedBy);
}

public sealed record ErpMenuItemDto(
    string Key,
    string GroupKey,
    string Name,
    string? Route,
    string? Icon,
    int DisplayOrder,
    string? RequiredFeatureKey,
    string? RequiredPermission);

public sealed record ErpMenuGroupDto(
    string Key,
    string Name,
    string? Icon,
    int DisplayOrder,
    IReadOnlyList<ErpMenuItemDto> Items);

public sealed record ErpMenuDto(
    IReadOnlyList<ErpMenuGroupDto> Groups,
    IReadOnlyList<string> EnabledFeatures);
