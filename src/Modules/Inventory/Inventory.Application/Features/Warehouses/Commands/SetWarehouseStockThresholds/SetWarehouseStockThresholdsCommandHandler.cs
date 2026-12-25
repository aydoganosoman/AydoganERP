using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.Warehouses.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Warehouses.Commands.SetWarehouseStockThresholds;

public class SetWarehouseStockThresholdsCommandHandler(IInventoryDbContext db)
    : ICommandHandler<SetWarehouseStockThresholdsCommand, WarehouseStockDto>
{
    public async Task<WarehouseStockDto> Handle(SetWarehouseStockThresholdsCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.WarehouseId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.WarehouseId} numaralı depo bulunamadı.");
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");

        var stock = await StockLedgerService.GetOrCreateWarehouseStockAsync(db, warehouse.Id, product.Id, cancellationToken);
        stock.SetThresholds(request.MinStockLevel, request.MaxStockLevel);
        await db.SaveChangesAsync(cancellationToken);

        return new WarehouseStockDto(
            warehouse.Id,
            warehouse.Code,
            warehouse.Name,
            product.Id,
            product.Sku,
            product.Name,
            product.UnitCode,
            stock.OnHandQuantity,
            stock.ReservedQuantity,
            stock.AvailableQuantity,
            stock.InTransitInQuantity,
            stock.MinStockLevel,
            stock.MaxStockLevel,
            stock.AverageUnitCost,
            stock.IsBelowMinimum,
            stock.UpdatedAt);
    }
}
