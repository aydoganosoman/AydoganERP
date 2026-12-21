using System.Globalization;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockDocuments.Common;

/// <summary>Turns a document's lines into stock movements, one per goods product, through the product's own rules.</summary>
internal static class StockPoster
{
    /// <summary>
    /// Adds what the document has not moved yet. Services, unknown products and products already posted are left out; a
    /// product whose line unit the card does not have is left out whole, with a warning. Stock may go below zero; that is a
    /// warning too.
    /// </summary>
    public static async Task<IReadOnlyList<string>> PostAsync(IInventoryDbContext db, StockDocument document, CancellationToken cancellationToken)
    {
        var lines = document.Lines.Where(l => l.Quantity != 0).ToList();
        var ids = lines.Select(l => l.ProductId).Distinct().ToArray();
        var warnings = new List<string>();
        if (ids.Length == 0)
        {
            return warnings;
        }

        await db.LockProductsAsync(ids, cancellationToken);
        var products = await db.Products.Include(p => p.Units).Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);
        var posted = await db.StockMovements.Where(m => m.SourceType == document.SourceType && m.SourceId == document.SourceId)
            .Select(m => m.ProductId).ToListAsync(cancellationToken);

        foreach (var product in products.Where(p => p.ProductType == ProductType.Goods && !posted.Contains(p.Id)).OrderBy(p => p.Sku))
        {
            var productLines = lines.Where(l => l.ProductId == product.Id).ToList();
            var codes = productLines.Select(l => CodeOf(l, product)).ToList();
            var missing = codes.FirstOrDefault(c => c is not null && product.Units.All(u => u.UnitCode != c));
            if (missing is not null)
            {
                warnings.Add($"{product.Sku} ({product.Name}): '{missing}' birimi ürün kartında tanımlı değil, stok hareketi oluşmadı. " +
                    "Birimi ürüne ekleyip belgedeki stok hareketini tamamlayın.");
                continue;
            }

            var direction = document.MovementType.Direction() ?? 1;
            var quantity = direction * Math.Round(
                productLines.Sum(l => l.Quantity * (product.FindUnit(l.UnitCode)?.Multiplier ?? 1)), 4, MidpointRounding.AwayFromZero);
            if (quantity == 0)
            {
                continue; // Lines that cancel out, or too little to count in the base unit.
            }

            // The unit the quantity was entered in is kept only when every line used the same further unit.
            var unit = codes.Distinct().Count() == 1 ? codes[0] : null;

            product.AdjustStock(quantity);
            db.StockMovements.Add(new StockMovement(Guid.NewGuid(), product.Id, quantity, document.MovementType, document.Reference,
                notes: null, unit, unit is null ? null : direction * productLines.Sum(l => l.Quantity), document.MovedAt,
                document.SourceType, document.SourceId));

            if (product.StockQuantity < 0)
            {
                warnings.Add($"{product.Sku} ({product.Name}): stok {product.StockQuantity.ToString("0.####", CultureInfo.InvariantCulture)} oldu (eksi bakiye).");
            }
        }

        return warnings;
    }

    /// <summary>The line's further unit, or null for the base unit.</summary>
    private static string? CodeOf(StockDocumentLine line, Product product)
    {
        var code = line.UnitCode?.Trim().ToUpperInvariant();
        return string.IsNullOrEmpty(code) || code == product.UnitCode ? null : code;
    }
}
