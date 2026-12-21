using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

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

        // Reversed from the document's own movements, so a document that moved nothing gives nothing back.
        var reversal = request.SourceType + "Cancellation";
        var originals = await db.StockMovements.AsNoTracking()
            .Where(m => m.SourceType == request.SourceType && m.SourceId == request.SourceId).ToListAsync(cancellationToken);
        var reversed = await db.StockMovements.Where(m => m.SourceType == reversal && m.SourceId == request.SourceId)
            .Select(m => m.ProductId).ToListAsync(cancellationToken);
        var open = originals.Where(m => !reversed.Contains(m.ProductId)).ToList();
        if (open.Count > 0)
        {
            var ids = open.Select(m => m.ProductId).Distinct().ToArray();
            await db.LockProductsAsync(ids, cancellationToken);
            var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
            foreach (var original in open.Where(m => products.ContainsKey(m.ProductId)))
            {
                products[original.ProductId].AdjustStock(-original.Quantity);
                db.StockMovements.Add(new StockMovement(Guid.NewGuid(), original.ProductId, -original.Quantity, StockMovementType.Adjustment,
                    request.Reference, notes: null, original.UnitCode, -original.UnitQuantity, request.CancelledAt, reversal, request.SourceId));
            }
        }

        document.Cancel();
        await db.SaveChangesAsync(cancellationToken);
        return StockDocumentDto.From(document);
    }
}
