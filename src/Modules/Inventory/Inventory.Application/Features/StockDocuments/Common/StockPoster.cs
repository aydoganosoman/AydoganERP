using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Common;

/// <summary>Turns a document's lines into warehouse-aware stock movements, one per (warehouse, goods product).</summary>
internal static class StockPoster
{
    /// <summary>
    /// Adds what the document has not moved yet. Services, unknown products, inactive/missing warehouses, and already-posted
    /// (warehouse, product) pairs are skipped (with warnings where actionable).
    /// </summary>
    public static async Task<IReadOnlyList<string>> PostAsync(
        IInventoryDbContext db,
        StockDocument document,
        IStockSettings? settings,
        CancellationToken cancellationToken)
    {
        var lines = document.Lines.Where(l => l.Quantity != 0).ToList();
        var warnings = new List<string>();
        if (lines.Count == 0)
        {
            return warnings;
        }

        var defaultWarehouse = await StockLedgerService.ResolveDefaultWarehouseAsync(db, cancellationToken);
        var effectiveLines = lines.Select(l => (Line: l, WarehouseId: l.WarehouseId ?? document.DefaultWarehouseId ?? defaultWarehouse.Id))
            .ToList();

        var productIds = effectiveLines.Select(x => x.Line.ProductId).Distinct().OrderBy(id => id).ToArray();
        var warehouseIds = effectiveLines.Select(x => x.WarehouseId).Distinct().OrderBy(id => id).ToArray();

        await db.LockProductsAsync(productIds, cancellationToken);
        await db.LockWarehouseStocksAsync(warehouseIds, productIds, cancellationToken);

        var products = await db.Products.Include(p => p.Units)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var warehouses = db.Warehouses.Local.Where(w => warehouseIds.Contains(w.Id)).ToDictionary(w => w.Id);
        var missingWarehouseIds = warehouseIds.Where(id => !warehouses.ContainsKey(id)).ToArray();
        if (missingWarehouseIds.Length > 0)
        {
            var loaded = await db.Warehouses.Where(w => missingWarehouseIds.Contains(w.Id)).ToListAsync(cancellationToken);
            foreach (var wh in loaded)
            {
                warehouses[wh.Id] = wh;
            }
        }

        var postedPairs = (await db.StockMovements
            .Where(m => m.SourceType == document.SourceType && m.SourceId == document.SourceId)
            .Select(m => new { m.WarehouseId, m.ProductId })
            .ToListAsync(cancellationToken))
            .Select(p => (p.WarehouseId, p.ProductId))
            .ToHashSet();

        var companyPolicy = settings is not null && db.CurrentDbTransaction is not null
            ? await settings.NegativeStockPolicyAsync(db.CurrentDbTransaction, cancellationToken)
            : NegativeStockPolicy.Warn;

        var groups = effectiveLines
            .GroupBy(x => (x.WarehouseId, x.Line.ProductId))
            .OrderBy(g => products.TryGetValue(g.Key.ProductId, out var p) ? p.Sku : string.Empty)
            .ThenBy(g => g.Key.WarehouseId);

        foreach (var group in groups)
        {
            var (warehouseId, productId) = group.Key;
            if (postedPairs.Contains((warehouseId, productId)))
            {
                continue;
            }

            if (!products.TryGetValue(productId, out var product) || product.ProductType != ProductType.Goods)
            {
                continue;
            }

            if (!warehouses.TryGetValue(warehouseId, out var warehouse))
            {
                warnings.Add($"{product.Sku} ({product.Name}): '{warehouseId}' deposu bulunamadı, stok hareketi oluşmadı.");
                continue;
            }

            if (!warehouse.IsActive)
            {
                warnings.Add($"{product.Sku} ({product.Name}) [{warehouse.Code}]: depo pasif durumda, stok hareketi oluşmadı.");
                continue;
            }

            var groupLines = group.Select(g => g.Line).ToList();
            var codes = groupLines.Select(l => CodeOf(l, product)).ToList();
            var missing = codes.FirstOrDefault(c => c is not null && product.Units.All(u => u.UnitCode != c));
            if (missing is not null)
            {
                warnings.Add($"{product.Sku} ({product.Name}) [{warehouse.Code}]: '{missing}' birimi ürün kartında tanımlı değil, stok hareketi oluşmadı. " +
                    "Birimi ürüne ekleyip belgedeki stok hareketini tamamlayın.");
                continue;
            }

            var direction = document.MovementType.Direction() ?? 1;
            var quantity = direction * Math.Round(
                groupLines.Sum(l => l.Quantity * (product.FindUnit(l.UnitCode)?.Multiplier ?? 1)), 4, MidpointRounding.AwayFromZero);
            if (quantity == 0)
            {
                continue; // Lines that cancel out, or too little to count in the base unit.
            }

            // The unit the quantity was entered in is kept only when every line in the group used the same further unit.
            var unit = codes.Distinct().Count() == 1 ? codes[0] : null;
            var policy = warehouse.AllowNegativeStock.HasValue
                ? (warehouse.AllowNegativeStock.Value ? NegativeStockPolicy.Allow : NegativeStockPolicy.Block)
                : companyPolicy;

            var result = await StockLedgerService.ApplyMovementAsync(
                db,
                product,
                warehouse,
                quantity,
                document.MovementType,
                policy,
                throwOnBlock: false,
                referenceDocument: document.Reference,
                notes: null,
                unitCode: unit,
                unitQuantity: unit is null ? null : direction * groupLines.Sum(l => l.Quantity),
                movedAt: document.MovedAt,
                sourceType: document.SourceType,
                sourceId: document.SourceId,
                cancellationToken: cancellationToken);

            if (result.Warning is not null)
            {
                warnings.Add(result.Warning);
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
