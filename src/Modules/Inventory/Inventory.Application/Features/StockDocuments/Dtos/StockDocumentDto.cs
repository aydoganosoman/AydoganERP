using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Dtos;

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

        var lines = d.Lines.Where(l => l.Quantity != 0).ToList();
        if (lines.Count == 0)
        {
            return dto;
        }

        var defaultWarehouseId = d.DefaultWarehouseId
            ?? await db.Warehouses.AsNoTracking()
                .Where(w => w.IsDefault && w.IsActive)
                .Select(w => (Guid?)w.Id)
                .FirstOrDefaultAsync(cancellationToken);

        var ids = lines.Select(l => l.ProductId).Distinct().ToArray();
        var goodsIds = (await db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.ProductType == ProductType.Goods)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var movedPairs = (await db.StockMovements.AsNoTracking()
            .Where(m => m.SourceType == d.SourceType && m.SourceId == d.SourceId)
            .Select(m => new { m.WarehouseId, m.ProductId })
            .ToListAsync(cancellationToken))
            .Select(x => (x.WarehouseId, x.ProductId))
            .ToHashSet();

        var incomplete = lines
            .Where(l => goodsIds.Contains(l.ProductId))
            .Select(l => (WarehouseId: l.WarehouseId ?? defaultWarehouseId ?? Guid.Empty, l.ProductId))
            .Distinct()
            .Any(pair => !movedPairs.Contains(pair));

        return dto with { Incomplete = incomplete };
    }
}
