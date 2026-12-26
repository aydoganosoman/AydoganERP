using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockCounts.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockCounts.Commands.CreateStockCount;

public class CreateStockCountCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateStockCountCommand, StockCountDto>
{
    public async Task<StockCountDto> Handle(CreateStockCountCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        var year = (request.CountDate.Kind == DateTimeKind.Utc ? request.CountDate.AddHours(3) : request.CountDate).Year;
        var countNumber = await db.NextVoucherNumberAsync("SYM", year, cancellationToken);

        var count = StockCount.Create(Guid.NewGuid(), countNumber, warehouse.Id, request.CountDate, request.Notes);
        count.BranchId = warehouse.BranchId;

        if (request.ProductIds is { Count: > 0 })
        {
            var ids = request.ProductIds.Distinct().ToList();
            var products = await db.Products.AsNoTracking()
                .Where(p => ids.Contains(p.Id) && p.ProductType == ProductType.Goods)
                .OrderBy(p => p.Sku)
                .Select(p => new { p.Id, p.PurchasePrice })
                .ToListAsync(cancellationToken);

            var stocks = await db.WarehouseStocks.AsNoTracking()
                .Where(s => s.WarehouseId == warehouse.Id && ids.Contains(s.ProductId))
                .ToDictionaryAsync(s => s.ProductId, cancellationToken);

            foreach (var product in products)
            {
                var stock = stocks.GetValueOrDefault(product.Id);
                var unitCost = stock is { AverageUnitCost: > 0 } ? stock.AverageUnitCost : product.PurchasePrice;
                count.AddSnapshotLine(product.Id, stock?.OnHandQuantity ?? 0m, unitCost);
            }
        }
        else
        {
            var stocksQuery = db.WarehouseStocks.AsNoTracking()
                .Where(s => s.WarehouseId == warehouse.Id);
            if (!request.IncludeZeroBalances)
            {
                stocksQuery = stocksQuery.Where(s => s.OnHandQuantity != 0);
            }

            var snapshots = await (
                from s in stocksQuery
                join p in db.Products.AsNoTracking() on s.ProductId equals p.Id
                where p.ProductType == ProductType.Goods
                orderby p.Sku
                select new
                {
                    s.ProductId,
                    s.OnHandQuantity,
                    UnitCost = s.AverageUnitCost > 0 ? s.AverageUnitCost : p.PurchasePrice
                })
                .ToListAsync(cancellationToken);

            foreach (var snapshot in snapshots)
            {
                count.AddSnapshotLine(snapshot.ProductId, snapshot.OnHandQuantity, snapshot.UnitCost);
            }
        }

        db.StockCounts.Add(count);
        await db.SaveChangesAsync(cancellationToken);

        return StockCountDto.From(count);
    }
}
