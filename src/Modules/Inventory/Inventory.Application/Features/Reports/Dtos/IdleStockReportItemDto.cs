namespace Inventory.Application.Features.Reports.Dtos;

public record IdleStockReportItemDto(
    Guid WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    Guid ProductId,
    string ProductSku,
    string ProductName,
    string UnitCode,
    decimal OnHandQuantity,
    decimal AverageUnitCost,
    decimal TotalValue,
    decimal TotalInQuantity,
    decimal TotalOutQuantity,
    DateTime? LastMovedAt,
    int? DaysSinceLastMove,
    bool IsIdle);
