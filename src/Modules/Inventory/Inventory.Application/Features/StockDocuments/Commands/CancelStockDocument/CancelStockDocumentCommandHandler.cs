using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockDocuments.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Commands.CancelStockDocument;

public class CancelStockDocumentCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CancelStockDocumentCommand, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(CancelStockDocumentCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.SourceId, cancellationToken);
        var document = await db.StockDocuments.FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (document is null)
        {
            // The issue has not arrived yet: remember, so that it moves nothing when it does.
            document = new StockDocument(request.SourceType, request.SourceId, request.Reference, StockDocumentStatus.Cancelled,
                StockMovementType.Adjustment, request.CancelledAt, []);
            db.StockDocuments.Add(document);
        }

        // Reversed from the document's own movements per (warehouse, product), so a document that moved nothing gives nothing back.
        var reversal = request.SourceType + "Cancellation";
        var originals = await db.StockMovements.AsNoTracking()
            .Where(m => m.SourceType == request.SourceType && m.SourceId == request.SourceId).ToListAsync(cancellationToken);
        var reversedPairs = (await db.StockMovements
            .Where(m => m.SourceType == reversal && m.SourceId == request.SourceId)
            .Select(m => new { m.WarehouseId, m.ProductId })
            .ToListAsync(cancellationToken))
            .Select(x => (x.WarehouseId, x.ProductId))
            .ToHashSet();

        var open = originals.Where(m => !reversedPairs.Contains((m.WarehouseId, m.ProductId))).ToList();
        if (open.Count > 0)
        {
            var productIds = open.Select(m => m.ProductId).Distinct().OrderBy(id => id).ToArray();
            var warehouseIds = open.Select(m => m.WarehouseId).Distinct().OrderBy(id => id).ToArray();
            await db.LockProductsAsync(productIds, cancellationToken);
            await db.LockWarehouseStocksAsync(warehouseIds, productIds, cancellationToken);

            var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
            var warehouses = await db.Warehouses.Where(w => warehouseIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, cancellationToken);

            foreach (var original in open.Where(m => products.ContainsKey(m.ProductId) && warehouses.ContainsKey(m.WarehouseId)))
            {
                await StockLedgerService.ApplyMovementAsync(
                    db,
                    products[original.ProductId],
                    warehouses[original.WarehouseId],
                    -original.Quantity,
                    StockMovementType.Adjustment,
                    NegativeStockPolicy.Allow,
                    throwOnBlock: false,
                    referenceDocument: request.Reference,
                    notes: null,
                    unitCode: original.UnitCode,
                    unitQuantity: original.UnitQuantity.HasValue ? -original.UnitQuantity.Value : null,
                    movedAt: request.CancelledAt,
                    sourceType: reversal,
                    sourceId: request.SourceId,
                    cancellationToken: cancellationToken);
            }
        }

        document.Cancel();
        await db.SaveChangesAsync(cancellationToken);
        return StockDocumentDto.From(document);
    }
}
