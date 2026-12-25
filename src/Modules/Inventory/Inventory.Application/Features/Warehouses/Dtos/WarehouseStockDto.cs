namespace Inventory.Application.Features.Warehouses.Dtos;

public record WarehouseStockDto(
    Guid WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    Guid ProductId,
    string ProductSku,
    string ProductName,
    string UnitCode,
    decimal OnHandQuantity,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal InTransitInQuantity,
    decimal? MinStockLevel,
    decimal? MaxStockLevel,
    decimal AverageUnitCost,
    bool IsBelowMinimum,
    DateTime UpdatedAt);
