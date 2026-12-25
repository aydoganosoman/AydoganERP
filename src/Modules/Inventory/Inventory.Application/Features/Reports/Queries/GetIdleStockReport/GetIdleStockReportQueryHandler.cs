using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Reports.Queries.GetIdleStockReport;

public class GetIdleStockReportQueryHandler(IInventoryDbContext db)
    : IQueryHandler<GetIdleStockReportQuery, IReadOnlyList<IdleStockReportItemDto>>
{
    public async Task<IReadOnlyList<IdleStockReportItemDto>> Handle(
        GetIdleStockReportQuery request,
        CancellationToken cancellationToken)
    {
        var idleDays = request.IdleDays > 0 ? request.IdleDays : 90;
        var now = DateTime.UtcNow;
        var from = request.From.HasValue ? DateTime.SpecifyKind(request.From.Value, DateTimeKind.Utc) : now.AddDays(-idleDays);
        var to = request.To.HasValue ? DateTime.SpecifyKind(request.To.Value, DateTimeKind.Utc) : now;

        var stocksQuery =
            from stock in db.WarehouseStocks.AsNoTracking()
            join warehouse in db.Warehouses.AsNoTracking() on stock.WarehouseId equals warehouse.Id
            join product in db.Products.AsNoTracking() on stock.ProductId equals product.Id
            where product.ProductType == ProductType.Goods && stock.OnHandQuantity > 0
            select new { stock, warehouse, product };

        if (request.WarehouseId.HasValue)
            stocksQuery = stocksQuery.Where(x => x.stock.WarehouseId == request.WarehouseId.Value);

        var stocks = await stocksQuery
            .OrderBy(x => x.warehouse.Code)
            .ThenBy(x => x.product.Sku)
            .Select(x => new
            {
                x.warehouse.Id,
                x.warehouse.Code,
                WarehouseName = x.warehouse.Name,
                ProductId = x.product.Id,
                x.product.Sku,
                ProductName = x.product.Name,
                x.product.UnitCode,
                x.stock.OnHandQuantity,
                x.stock.AverageUnitCost
            })
            .ToListAsync(cancellationToken);

        if (stocks.Count == 0)
        {
            return [];
        }

        var warehouseIds = stocks.Select(s => s.Id).Distinct().ToList();
        var productIds = stocks.Select(s => s.ProductId).Distinct().ToList();

        var lastMoved = await db.StockMovements.AsNoTracking()
            .Where(m => warehouseIds.Contains(m.WarehouseId) && productIds.Contains(m.ProductId))
            .GroupBy(m => new { m.WarehouseId, m.ProductId })
            .Select(g => new { g.Key.WarehouseId, g.Key.ProductId, LastMovedAt = g.Max(m => m.MovedAt) })
            .ToDictionaryAsync(x => (x.WarehouseId, x.ProductId), x => (DateTime?)x.LastMovedAt, cancellationToken);

        var periodAgg = await db.StockMovements.AsNoTracking()
            .Where(m => warehouseIds.Contains(m.WarehouseId)
                && productIds.Contains(m.ProductId)
                && m.MovedAt >= from
                && m.MovedAt <= to)
            .GroupBy(m => new { m.WarehouseId, m.ProductId })
            .Select(g => new
            {
                g.Key.WarehouseId,
                g.Key.ProductId,
                InQty = g.Where(m => m.Quantity > 0).Sum(m => m.Quantity),
                OutQty = g.Where(m => m.Quantity < 0).Sum(m => -m.Quantity)
            })
            .ToDictionaryAsync(x => (x.WarehouseId, x.ProductId), x => (x.InQty, x.OutQty), cancellationToken);

        return stocks.Select(s =>
        {
            var key = (s.Id, s.ProductId);
            var last = lastMoved.GetValueOrDefault(key);
            var daysSince = last.HasValue ? Math.Max(0, (int)(now - last.Value).TotalDays) : (int?)null;
            var agg = periodAgg.GetValueOrDefault(key);
            var isIdle = !last.HasValue || (daysSince >= idleDays);
            var totalValue = Math.Round(s.OnHandQuantity * s.AverageUnitCost, 2, MidpointRounding.AwayFromZero);

            return new IdleStockReportItemDto(
                s.Id,
                s.Code,
                s.WarehouseName,
                s.ProductId,
                s.Sku,
                s.ProductName,
                s.UnitCode,
                s.OnHandQuantity,
                s.AverageUnitCost,
                totalValue,
                agg.InQty,
                agg.OutQty,
                last,
                daysSince,
                isIdle);
        }).ToList();
    }
}
