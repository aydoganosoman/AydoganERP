using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockCounts.Commands.RecordStockCountLines;

public class RecordStockCountLinesCommandHandler(IInventoryDbContext db)
    : ICommandHandler<RecordStockCountLinesCommand, StockCountDto>
{
    public async Task<StockCountDto> Handle(RecordStockCountLinesCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.CountId, cancellationToken);
        var count = await db.StockCounts.Include(c => c.Lines)
            .FirstOrDefaultAsync(c => c.Id == request.CountId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.CountId} numaralı stok sayımı bulunamadı.");

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var stocks = await db.WarehouseStocks.AsNoTracking()
            .Where(s => s.WarehouseId == count.WarehouseId && productIds.Contains(s.ProductId))
            .ToDictionaryAsync(s => s.ProductId, cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var item in request.Lines)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                throw new KeyNotFoundException($"{item.ProductId} numaralı ürün bulunamadı.");
            }

            Guard.Against(product.ProductType != ProductType.Goods, $"'{product.Sku}' hizmet kartıdır; sayılamaz.");
            var stock = stocks.GetValueOrDefault(item.ProductId);
            var fallbackUnitCost = stock is { AverageUnitCost: > 0 } ? stock.AverageUnitCost : product.PurchasePrice;
            count.RecordLineCount(item.ProductId, item.CountedQuantity, stock?.OnHandQuantity ?? 0m, fallbackUnitCost, item.Notes, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return StockCountDto.From(count);
    }
}
