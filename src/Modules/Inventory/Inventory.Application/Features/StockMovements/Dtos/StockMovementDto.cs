using Inventory.Domain.Entities;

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
    decimal? UnitQuantity = null)
{
    public static StockMovementDto From(StockMovement sm) =>
        new(sm.Id, sm.ProductId, sm.Quantity, sm.MovementType,
            sm.ReferenceDocument, sm.Notes, sm.MovedAt, sm.UnitCode, sm.UnitQuantity);
}
