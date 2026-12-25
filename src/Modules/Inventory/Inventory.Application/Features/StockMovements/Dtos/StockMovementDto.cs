using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockMovements.Dtos;

public record StockMovementDto(
    Guid Id,
    Guid ProductId,
    decimal Quantity,
    StockMovementType MovementType,
    string? ReferenceDocument,
    string? Notes,
    DateTime MovedAt,
    string? UnitCode = null,
    decimal? UnitQuantity = null,
    Guid? WarehouseId = null,
    Guid? CounterWarehouseId = null,
    Guid? VoucherId = null,
    decimal? UnitCost = null,
    string? ReasonCode = null,
    decimal? BalanceAfter = null,
    Guid? LocationId = null,
    Guid? LotId = null,
    string? SerialNumber = null)
{
    public static StockMovementDto From(StockMovement sm) =>
        new(sm.Id, sm.ProductId, sm.Quantity, sm.MovementType,
            sm.ReferenceDocument, sm.Notes, sm.MovedAt, sm.UnitCode, sm.UnitQuantity,
            sm.WarehouseId, sm.CounterWarehouseId, sm.VoucherId, sm.UnitCost, sm.ReasonCode, sm.BalanceAfter,
            sm.LocationId, sm.LotId, sm.SerialNumber);
}
