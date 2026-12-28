using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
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
    [property: ApiField(Filterable = true)] Guid? WarehouseId = null,
    Guid? CounterWarehouseId = null,
    Guid? VoucherId = null,
    decimal? UnitCost = null,
    string? ReasonCode = null,
    decimal? BalanceAfter = null,
    [property: ApiField(Filterable = true)] Guid? LocationId = null,
    Guid? LotId = null,
    string? SerialNumber = null,
    [property: ApiField(Filterable = true)] Guid? BranchId = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchCode = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchName = null,
    string? WarehouseCode = null,
    string? WarehouseName = null,
    string? CounterWarehouseCode = null,
    string? CounterWarehouseName = null,
    string? LocationCode = null,
    string? LocationName = null)
{
    public static StockMovementDto From(StockMovement sm) =>
        new(sm.Id, sm.ProductId, sm.Quantity, sm.MovementType,
            sm.ReferenceDocument, sm.Notes, sm.MovedAt, sm.UnitCode, sm.UnitQuantity,
            sm.WarehouseId, sm.CounterWarehouseId, sm.VoucherId, sm.UnitCost, sm.ReasonCode, sm.BalanceAfter,
            sm.LocationId, sm.LotId, sm.SerialNumber, sm.BranchId);
}
