using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Queries.ListWarehouseStocks;

public class ListWarehouseStocksQueryHandler(IInventoryDbContext db)
    : IQueryHandler<ListWarehouseStocksQuery, PagedResult<WarehouseStockDto>>
{
    public async Task<PagedResult<WarehouseStockDto>> Handle(ListWarehouseStocksQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page > 0 ? request.Page : 1;
        var pageSize = request.PageSize is > 0 and <= 200 ? request.PageSize : 50;

        var query =
            from stock in db.WarehouseStocks.AsNoTracking()
            join warehouse in db.Warehouses.AsNoTracking() on stock.WarehouseId equals warehouse.Id
            join product in db.Products.AsNoTracking() on stock.ProductId equals product.Id
            select new { stock, warehouse, product };

        if (request.WarehouseId.HasValue)
            query = query.Where(x => x.stock.WarehouseId == request.WarehouseId.Value);

        if (request.ProductId.HasValue)
            query = query.Where(x => x.stock.ProductId == request.ProductId.Value);

        if (request.LowStockOnly == true)
            query = query.Where(x => x.stock.MinStockLevel.HasValue && x.stock.OnHandQuantity < x.stock.MinStockLevel.Value);

        if (request.NonZeroOnly == true)
            query = query.Where(x => x.stock.OnHandQuantity != 0 || x.stock.ReservedQuantity != 0 || x.stock.InTransitInQuantity != 0);

        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var term = request.Q.Trim().ToLower();
            query = query.Where(x =>
                x.product.Sku.ToLower().Contains(term) ||
                x.product.Name.ToLower().Contains(term) ||
                x.warehouse.Code.ToLower().Contains(term) ||
                x.warehouse.Name.ToLower().Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.warehouse.Code)
            .ThenBy(x => x.product.Sku)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new WarehouseStockDto(
                x.warehouse.Id,
                x.warehouse.Code,
                x.warehouse.Name,
                x.product.Id,
                x.product.Sku,
                x.product.Name,
                x.product.UnitCode,
                x.stock.OnHandQuantity,
                x.stock.ReservedQuantity,
                x.stock.OnHandQuantity - x.stock.ReservedQuantity,
                x.stock.InTransitInQuantity,
                x.stock.MinStockLevel,
                x.stock.MaxStockLevel,
                x.stock.AverageUnitCost,
                x.stock.MinStockLevel.HasValue && x.stock.OnHandQuantity < x.stock.MinStockLevel.Value,
                x.stock.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<WarehouseStockDto>(items, page, pageSize, total);
    }
}
