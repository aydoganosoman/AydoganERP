using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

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

        var ids = d.Lines.Where(l => l.Quantity != 0).Select(l => l.ProductId).Distinct().ToArray();
        var moved = db.StockMovements.AsNoTracking().Where(m => m.SourceType == d.SourceType && m.SourceId == d.SourceId).Select(m => m.ProductId);
        return dto with
        {
            Incomplete = await db.Products.AsNoTracking().AnyAsync(
                p => ids.Contains(p.Id) && p.ProductType == ProductType.Goods && !moved.Contains(p.Id), cancellationToken)
        };
    }
}
