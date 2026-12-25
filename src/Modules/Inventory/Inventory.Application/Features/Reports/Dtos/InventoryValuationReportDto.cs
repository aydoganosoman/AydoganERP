namespace Inventory.Application.Features.Reports.Dtos;

public record InventoryValuationItemDto(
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
    decimal AverageUnitCost,
    decimal TotalValue);

public record WarehouseValuationSummaryDto(
    Guid WarehouseId,
    string WarehouseCode,
    string WarehouseName,
    int ItemCount,
    decimal TotalOnHandQuantity,
    decimal TotalValue);

public record InventoryValuationReportDto(
    DateTime GeneratedAtUtc,
    string Currency,
    decimal GrandTotalValue,
    IReadOnlyList<WarehouseValuationSummaryDto> Warehouses,
    IReadOnlyList<InventoryValuationItemDto> Items);
