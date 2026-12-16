using Inventory.Domain.Entities;

namespace Inventory.Application.StockMovements;

public record StockMovementDto(
    Guid Id,
    Guid ProductId,
    int Quantity,
    StockMovementType MovementType,
    string? ReferenceDocument,
    string? Notes,
    DateTime MovedAt)
{
    public static StockMovementDto From(StockMovement sm) =>
        new(sm.Id, sm.ProductId, sm.Quantity, sm.MovementType,
            sm.ReferenceDocument, sm.Notes, sm.MovedAt);
}
