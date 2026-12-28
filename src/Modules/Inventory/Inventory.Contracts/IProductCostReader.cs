namespace Inventory.Contracts;

/// <summary>Key identifying a single product's movement unit cost for a specific source document.</summary>
public sealed record ProductDocumentCostKey(string SourceType, Guid SourceId, Guid ProductId);

/// <summary>Batched cost lookup result: document-specific movement unit costs + current product purchase price fallback.</summary>
public sealed record ProductCostLookupResult(
    IReadOnlyDictionary<ProductDocumentCostKey, decimal> MovementUnitCosts,
    IReadOnlyDictionary<Guid, decimal> ProductPurchasePrices);

/// <summary>Cross-module batch cost reader owned by Inventory for profitability/COGS reporting.</summary>
public interface IProductCostReader
{
    Task<ProductCostLookupResult> GetUnitCostsAsync(
        IReadOnlyCollection<(string SourceType, Guid SourceId)> documents,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);
}
