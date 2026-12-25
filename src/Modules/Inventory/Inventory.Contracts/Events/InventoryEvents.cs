namespace Inventory.Contracts.Events;

public record StockMovementPostedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid MovementId,
    Guid WarehouseId,
    Guid ProductId,
    decimal Quantity,
    int MovementType,
    decimal? UnitCost,
    decimal? BalanceAfter,
    DateTime MovedAt,
    string? SourceType,
    Guid? SourceId,
    Guid? VoucherId);

public record StockLevelBelowMinimumIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid WarehouseId,
    string WarehouseCode,
    Guid ProductId,
    string ProductSku,
    string ProductName,
    decimal OnHandQuantity,
    decimal MinStockLevel,
    DateTime OccurredAt);
