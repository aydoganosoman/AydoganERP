using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Queries.GetProductStocksByWarehouse;

public class GetProductStocksByWarehouseQueryHandler(IInventoryDbContext db)
    : IQueryHandler<GetProductStocksByWarehouseQuery, IReadOnlyList<ProductWarehouseStockDto>>
{
    public async Task<IReadOnlyList<ProductWarehouseStockDto>> Handle(
        GetProductStocksByWarehouseQuery request,
        CancellationToken cancellationToken)
    {
        if (!await db.Products.AsNoTracking().AnyAsync(p => p.Id == request.ProductId, cancellationToken))
        {
            throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");
        }

        return await (
            from stock in db.WarehouseStocks.AsNoTracking()
            join warehouse in db.Warehouses.AsNoTracking() on stock.WarehouseId equals warehouse.Id
            where stock.ProductId == request.ProductId
            orderby warehouse.IsDefault descending, warehouse.Code
            select new ProductWarehouseStockDto(
                warehouse.Id,
                warehouse.Code,
                warehouse.Name,
                warehouse.IsDefault,
                warehouse.IsActive,
                stock.OnHandQuantity,
                stock.ReservedQuantity,
                stock.OnHandQuantity - stock.ReservedQuantity,
                stock.InTransitInQuantity,
                stock.MinStockLevel,
                stock.MaxStockLevel,
                stock.AverageUnitCost,
                stock.MinStockLevel.HasValue && stock.OnHandQuantity < stock.MinStockLevel.Value))
            .ToListAsync(cancellationToken);
    }
}
