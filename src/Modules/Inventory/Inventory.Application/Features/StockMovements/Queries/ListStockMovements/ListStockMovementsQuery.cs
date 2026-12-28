using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockMovements.Queries.ListStockMovements;

public record ListStockMovementsQuery(
    Guid? ProductId = null,
    int Page = 1,
    int PageSize = 50,
    Guid? WarehouseId = null,
    StockMovementType? MovementType = null,
    DateTime? From = null,
    DateTime? To = null,
    Guid? VoucherId = null,
    Guid? BranchId = null,
    Guid? LocationId = null)
    : IQuery<IReadOnlyList<StockMovementDto>>, IInventoryRequest;
