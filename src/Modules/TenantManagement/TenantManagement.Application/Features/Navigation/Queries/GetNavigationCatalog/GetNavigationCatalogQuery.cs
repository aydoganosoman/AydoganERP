using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Navigation.Dtos;

namespace TenantManagement.Application.Features.Navigation.Queries.GetNavigationCatalog;

public sealed record GetNavigationCatalogQuery(
    bool? IsVisible = null,
    string? ParentModuleKey = null) : IQuery<NavigationCatalogDto>;
