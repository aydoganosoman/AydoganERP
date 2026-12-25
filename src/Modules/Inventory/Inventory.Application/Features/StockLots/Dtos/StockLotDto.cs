using Inventory.Domain.Entities;

namespace Inventory.Application.Features.StockLots.Dtos;

public record StockLotDto(
    Guid Id,
    Guid ProductId,
    Guid WarehouseId,
    Guid? LocationId,
    string LotNumber,
    DateOnly? ManufactureDate,
    DateOnly? ExpiryDate,
    decimal OnHandQuantity,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal UnitCost,
    string? Notes,
    bool IsQuarantined,
    bool IsExpired,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static StockLotDto From(StockLot lot, DateOnly today) =>
        new(
            lot.Id, lot.ProductId, lot.WarehouseId, lot.LocationId, lot.LotNumber,
            lot.ManufactureDate, lot.ExpiryDate, lot.OnHandQuantity, lot.ReservedQuantity,
            lot.AvailableQuantity, lot.UnitCost, lot.Notes, lot.IsQuarantined,
            lot.IsExpired(today), lot.CreatedAt, lot.UpdatedAt);
}
