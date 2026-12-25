using Inventory.Contracts;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Services;

/// <summary>Reads warehouse stock availability under the current company's RLS scope.</summary>
public class StockAvailabilityReader : IStockAvailabilityReader
{
    private readonly InventoryDbContext _db;

    public StockAvailabilityReader(InventoryDbContext db) => _db = db;

    public async Task<IReadOnlyList<StockAvailabilityInfo>> GetAsync(
        Guid warehouseId,
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        if (warehouseId == Guid.Empty || productIds.Count == 0)
        {
            return [];
        }

        var ids = productIds.Distinct().ToList();
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            return await _db.WarehouseStocks.AsNoTracking()
                .Where(s => s.WarehouseId == warehouseId && ids.Contains(s.ProductId))
                .Select(s => new StockAvailabilityInfo(
                    s.WarehouseId,
                    s.ProductId,
                    s.OnHandQuantity,
                    s.ReservedQuantity,
                    s.OnHandQuantity - s.ReservedQuantity,
                    s.InTransitInQuantity))
                .ToListAsync(cancellationToken);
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
