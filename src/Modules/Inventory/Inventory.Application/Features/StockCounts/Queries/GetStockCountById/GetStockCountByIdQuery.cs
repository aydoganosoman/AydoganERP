using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;

namespace Inventory.Application.Features.StockCounts.Queries.GetStockCountById;

public record GetStockCountByIdQuery(Guid Id) : IQuery<StockCountDto>, IInventoryRequest;
