namespace Inventory.Application.Features.Warehouses.Dtos;

public record ProductWarehouseStockDto(
    Guid WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    bool IsDefault,
    bool IsActive,
    decimal OnHandQuantity,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal InTransitInQuantity,
    decimal? MinStockLevel,
    decimal? MaxStockLevel,
    decimal AverageUnitCost,
    bool IsBelowMinimum);
