using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockMovements.Queries.ListStockMovements;

public class ListStockMovementsQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListStockMovementsQuery, IReadOnlyList<StockMovementDto>>
{
    public async Task<IReadOnlyList<StockMovementDto>> Handle(ListStockMovementsQuery request, CancellationToken cancellationToken)
    {
        var query = db.StockMovements.AsNoTracking();

        if (request.ProductId.HasValue)
            query = query.Where(sm => sm.ProductId == request.ProductId.Value);

        if (request.WarehouseId.HasValue)
            query = query.Where(sm => sm.WarehouseId == request.WarehouseId.Value);

        if (request.MovementType.HasValue)
            query = query.Where(sm => sm.MovementType == request.MovementType.Value);

        if (request.From.HasValue)
            query = query.Where(sm => sm.MovedAt >= DateTime.SpecifyKind(request.From.Value, DateTimeKind.Utc));

        if (request.To.HasValue)
            query = query.Where(sm => sm.MovedAt <= DateTime.SpecifyKind(request.To.Value, DateTimeKind.Utc));

        if (request.VoucherId.HasValue)
            query = query.Where(sm => sm.VoucherId == request.VoucherId.Value);

        if (request.BranchId.HasValue)
            query = query.Where(sm => sm.BranchId == request.BranchId.Value);

        if (request.LocationId.HasValue)
            query = query.Where(sm => sm.LocationId == request.LocationId.Value);

        var items = await (
            from sm in query
            join b in db.BranchSnapshots.AsNoTracking() on sm.BranchId equals b.Id into branches
            from branch in branches.DefaultIfEmpty()
            join w in db.Warehouses.AsNoTracking() on sm.WarehouseId equals w.Id into warehouses
            from warehouse in warehouses.DefaultIfEmpty()
            join cw in db.Warehouses.AsNoTracking() on sm.CounterWarehouseId equals cw.Id into counterWarehouses
            from counterWarehouse in counterWarehouses.DefaultIfEmpty()
            join l in db.WarehouseLocations.AsNoTracking() on sm.LocationId equals l.Id into locations
            from location in locations.DefaultIfEmpty()
            orderby sm.MovedAt descending
            select new StockMovementDto(
                sm.Id, sm.ProductId, sm.Quantity, sm.MovementType, sm.ReferenceDocument, sm.Notes, sm.MovedAt,
                sm.UnitCode, sm.UnitQuantity, sm.WarehouseId, sm.CounterWarehouseId, sm.VoucherId,
                sm.UnitCost, sm.ReasonCode, sm.BalanceAfter, sm.LocationId, sm.LotId, sm.SerialNumber,
                sm.BranchId,
                branch != null ? branch.Code : null,
                branch != null ? branch.Name : null,
                warehouse != null ? warehouse.Code : null,
                warehouse != null ? warehouse.Name : null,
                counterWarehouse != null ? counterWarehouse.Code : null,
                counterWarehouse != null ? counterWarehouse.Name : null,
                location != null ? location.Code : null,
                location != null ? location.Name : null))
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var missingCounterWarehouseIds = items
            .Where(x => x.CounterWarehouseId.HasValue && x.CounterWarehouseCode is null)
            .Select(x => x.CounterWarehouseId!.Value)
            .Distinct()
            .ToArray();

        if (missingCounterWarehouseIds.Length == 0)
        {
            return items;
        }

        var crossBranchWarehouses = await db.ExecuteWithCompanyBranchScopeAsync(
            () => db.Warehouses.AsNoTracking()
                .Where(w => missingCounterWarehouseIds.Contains(w.Id))
                .Select(w => new { w.Id, w.Code, w.Name })
                .ToDictionaryAsync(w => w.Id, cancellationToken),
            cancellationToken);

        return items.Select(item =>
            item.CounterWarehouseId.HasValue
            && item.CounterWarehouseCode is null
            && crossBranchWarehouses.TryGetValue(item.CounterWarehouseId.Value, out var cw)
                ? item with { CounterWarehouseCode = cw.Code, CounterWarehouseName = cw.Name }
                : item)
            .ToList();
    }
}
