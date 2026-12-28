using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Navigation.Dtos;

namespace TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;

public sealed record UpdateNavigationCatalogCommand(
    IReadOnlyList<NavigationGroupInput> Groups,
    IReadOnlyList<NavigationModuleInput> Modules) : ICommand<NavigationCatalogDto>;
