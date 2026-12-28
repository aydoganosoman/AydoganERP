using Inventory.Application.Abstractions;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Services;

public sealed class ProductCostReader(IInventoryDbContext db) : IProductCostReader
{
    public async Task<ProductCostLookupResult> GetUnitCostsAsync(
        IReadOnlyCollection<(string SourceType, Guid SourceId)> documents,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        var movementCosts = new Dictionary<ProductDocumentCostKey, decimal>();
        var distinctProductIds = productIds.Distinct().ToArray();

        if (documents.Count == 0 && distinctProductIds.Length == 0)
        {
            return new ProductCostLookupResult(movementCosts, new Dictionary<Guid, decimal>());
        }

        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            if (documents.Count > 0 && distinctProductIds.Length > 0)
            {
                var sourceIds = documents.Select(d => d.SourceId).Distinct().ToArray();
                var docPairs = documents
                    .Select(d => (d.SourceType, d.SourceId))
                    .ToHashSet();

                var movements = await db.StockMovements
                    .AsNoTracking()
                    .Where(m => m.SourceType != null
                        && m.SourceId.HasValue
                        && sourceIds.Contains(m.SourceId.Value)
                        && distinctProductIds.Contains(m.ProductId)
                        && m.UnitCost.HasValue
                        && m.UnitCost.Value > 0m)
                    .Select(m => new { m.SourceType, SourceId = m.SourceId!.Value, m.ProductId, m.Quantity, UnitCost = m.UnitCost!.Value })
                    .ToListAsync(cancellationToken);

                var grouped = movements
                    .Where(m => docPairs.Contains((m.SourceType!, m.SourceId)))
                    .GroupBy(m => new ProductDocumentCostKey(m.SourceType!, m.SourceId, m.ProductId));

                foreach (var g in grouped)
                {
                    var totalQty = g.Sum(x => Math.Abs(x.Quantity));
                    if (totalQty > 0m)
                    {
                        var weighted = g.Sum(x => Math.Abs(x.Quantity) * x.UnitCost) / totalQty;
                        movementCosts[g.Key] = Math.Round(weighted, 6, MidpointRounding.AwayFromZero);
                    }
                }
            }

            var purchasePrices = distinctProductIds.Length == 0
                ? new Dictionary<Guid, decimal>()
                : await db.Products
                    .AsNoTracking()
                    .Where(p => distinctProductIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id, p => p.PurchasePrice, cancellationToken);

            return new ProductCostLookupResult(movementCosts, purchasePrices);
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
