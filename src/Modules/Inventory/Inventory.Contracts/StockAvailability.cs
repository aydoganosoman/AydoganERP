namespace Inventory.Contracts;

public record StockAvailabilityInfo(
    Guid WarehouseId,
    Guid ProductId,
    decimal OnHandQuantity,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal InTransitInQuantity);

/// <summary>Reads warehouse stock availability for other modules.</summary>
public interface IStockAvailabilityReader
{
    Task<IReadOnlyList<StockAvailabilityInfo>> GetAsync(
        Guid warehouseId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);
}
