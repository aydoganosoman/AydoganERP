namespace Inventory.Contracts;

public record WarehouseInfo(Guid Id, string Code, string Name, bool IsDefault, bool IsActive, Guid BranchId = default);

/// <summary>Reads the current company's warehouses. Implemented by the inventory module.</summary>
public interface IWarehouseDirectory
{
    /// <summary>Returns the warehouses matching the given IDs within the current company; unknown IDs are omitted.</summary>
    Task<IReadOnlyList<WarehouseInfo>> GetAsync(
        IReadOnlyCollection<Guid> warehouseIds,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the current company's default active warehouse, or null when none exists yet.</summary>
    Task<WarehouseInfo?> GetDefaultAsync(CancellationToken cancellationToken = default);
}
