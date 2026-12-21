using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;

namespace Inventory.Application.Features.StockMovements.Queries.ListStockMovements;

public record ListStockMovementsQuery(Guid? ProductId = null, int Page = 1, int PageSize = 50)
    : IQuery<IReadOnlyList<StockMovementDto>>, IInventoryRequest;
