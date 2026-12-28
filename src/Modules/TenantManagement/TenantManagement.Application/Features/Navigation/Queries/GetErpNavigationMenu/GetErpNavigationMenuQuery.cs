using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Navigation.Dtos;

namespace TenantManagement.Application.Features.Navigation.Queries.GetErpNavigationMenu;

public sealed record GetErpNavigationMenuQuery : IQuery<ErpMenuDto>;
