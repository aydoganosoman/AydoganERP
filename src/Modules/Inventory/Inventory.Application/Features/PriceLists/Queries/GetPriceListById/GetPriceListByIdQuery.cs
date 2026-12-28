using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.PriceLists.Dtos;

namespace Inventory.Application.Features.PriceLists.Queries.GetPriceListById;

public sealed record GetPriceListByIdQuery(Guid Id) : IQuery<PriceListDto>, IInventoryRequest;
