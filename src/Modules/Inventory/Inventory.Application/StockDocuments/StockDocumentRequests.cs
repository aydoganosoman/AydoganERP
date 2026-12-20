using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.StockDocuments;

/// <summary>
/// Where a document stands for stock. <paramref name="Status"/> is "Pending" while its event has not arrived;
/// <paramref name="Enabled"/> is false when completing found the company's setting off; <paramref name="Incomplete"/>
/// is true while some goods of the document have not moved.
/// </summary>
public record StockDocumentDto(string Status, IReadOnlyList<string> Warnings, bool Enabled = true, bool Incomplete = false)
{
    public static StockDocumentDto Pending { get; } = new("Pending", [], Incomplete: true);

    public static StockDocumentDto From(StockDocument d, bool enabled = true) =>
        new(d.Status.ToString(), d.Warnings, enabled, d.Status == StockDocumentStatus.SettingOff);

    /// <summary><see cref="From"/>, with a posted document's goods checked against what has moved.</summary>
    public static async Task<StockDocumentDto> OfAsync(IInventoryDbContext db, StockDocument d, CancellationToken cancellationToken)
    {
        var dto = From(d);
        if (d.Status != StockDocumentStatus.Posted)
        {
            return dto;
        }

        var ids = d.Lines.Where(l => l.Quantity != 0).Select(l => l.ProductId).Distinct().ToArray();
        var moved = db.StockMovements.Where(m => m.SourceType == d.SourceType && m.SourceId == d.SourceId).Select(m => m.ProductId);
        return dto with
        {
            Incomplete = await db.Products.AnyAsync(
                p => ids.Contains(p.Id) && p.ProductType == ProductType.Goods && !moved.Contains(p.Id), cancellationToken)
        };
    }
}

/// <summary>A document was issued elsewhere; move its goods once, if the company lets documents do that.</summary>
public record ApplyStockDocumentCommand(
    string SourceType,
    Guid SourceId,
    string? Reference,
    StockMovementType MovementType,
    DateTime MovedAt,
    IReadOnlyList<StockDocumentLine> Lines,
    bool CoveredByDespatches = false
) : IRequest<StockDocumentDto>, IInventoryRequest;

public class ApplyStockDocumentHandler(IInventoryDbContext db, IStockSettings settings)
    : IRequestHandler<ApplyStockDocumentCommand, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(ApplyStockDocumentCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.SourceId, cancellationToken);
        var existing = await db.StockDocuments.FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (existing is not null)
        {
            return StockDocumentDto.From(existing); // Delivered before, or cancelled before it got here.
        }

        var status = request.CoveredByDespatches ? StockDocumentStatus.CoveredByDespatches
            : await settings.StockFollowsDocumentsAsync(db.CurrentDbTransaction!, cancellationToken) ? StockDocumentStatus.Posted
            : StockDocumentStatus.SettingOff;
        var document = new StockDocument(request.SourceType, request.SourceId, request.Reference, status, request.MovementType,
            request.MovedAt, request.Lines);
        db.StockDocuments.Add(document);

        if (status == StockDocumentStatus.Posted)
        {
            document.Posted(await StockPoster.PostAsync(db, document, cancellationToken));
        }

        await db.SaveChangesAsync(cancellationToken);
        return StockDocumentDto.From(document);
    }
}

/// <summary>A document was cancelled elsewhere; give back what it moved.</summary>
public record CancelStockDocumentCommand(string SourceType, Guid SourceId, string? Reference, DateTime CancelledAt)
    : IRequest<StockDocumentDto>, IInventoryRequest;

public class CancelStockDocumentHandler(IInventoryDbContext db) : IRequestHandler<CancelStockDocumentCommand, StockDocumentDto>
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

/// <summary>
/// Posts what a document has not moved yet: after a unit was added to a product card, or after the company turned the setting
/// on. Products it has already moved are left as they are.
/// </summary>
public record CompleteStockDocumentCommand(string SourceType, Guid SourceId) : IRequest<StockDocumentDto>, IInventoryRequest;

public class CompleteStockDocumentHandler(IInventoryDbContext db, IStockSettings settings)
    : IRequestHandler<CompleteStockDocumentCommand, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(CompleteStockDocumentCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.SourceId, cancellationToken);
        var document = await db.StockDocuments.FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (document is null)
        {
            return StockDocumentDto.Pending;
        }

        if (document.Status is StockDocumentStatus.Cancelled or StockDocumentStatus.CoveredByDespatches)
        {
            return StockDocumentDto.From(document);
        }

        if (!await settings.StockFollowsDocumentsAsync(db.CurrentDbTransaction!, cancellationToken))
        {
            return StockDocumentDto.From(document, enabled: false);
        }

        document.Posted(await StockPoster.PostAsync(db, document, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        return await StockDocumentDto.OfAsync(db, document, cancellationToken);
    }
}

public record GetStockDocumentQuery(string SourceType, Guid SourceId) : IRequest<StockDocumentDto>, IInventoryRequest;

public class GetStockDocumentHandler(IInventoryDbContext db, IStockSettings settings) : IRequestHandler<GetStockDocumentQuery, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(GetStockDocumentQuery request, CancellationToken cancellationToken)
    {
        var document = await db.StockDocuments.AsNoTracking().FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (document is not null)
        {
            return await StockDocumentDto.OfAsync(db, document, cancellationToken);
        }

        // A document issued before stock followed events has movements but no record of its own.
        if (await db.StockMovements.AnyAsync(m => m.SourceType == request.SourceType && m.SourceId == request.SourceId, cancellationToken))
        {
            return new StockDocumentDto(nameof(StockDocumentStatus.Posted), []);
        }

        // With the setting off nothing is owed to stock, so there is nothing to wait for.
        return StockDocumentDto.Pending with { Enabled = await settings.StockFollowsDocumentsAsync(db.CurrentDbTransaction!, cancellationToken) };
    }
}
