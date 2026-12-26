using Inventory.Contracts;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Services;

/// <summary>The current company's warehouses, for modules that validate or reference warehouse IDs.</summary>
public class WarehouseDirectory : IWarehouseDirectory
{
    private readonly InventoryDbContext _db;

    public WarehouseDirectory(InventoryDbContext db) => _db = db;

    public async Task<IReadOnlyList<WarehouseInfo>> GetAsync(
        IReadOnlyCollection<Guid> warehouseIds,
        CancellationToken cancellationToken = default)
    {
        if (warehouseIds.Count == 0)
        {
            return [];
        }

        var ids = warehouseIds.Distinct().ToList();

        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            return await _db.Warehouses.AsNoTracking()
                .Where(w => ids.Contains(w.Id))
                .Select(w => new WarehouseInfo(w.Id, w.Code, w.Name, w.IsDefault, w.IsActive, w.BranchId))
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

    public async Task<WarehouseInfo?> GetDefaultAsync(CancellationToken cancellationToken = default)
    {
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            return await _db.Warehouses.AsNoTracking()
                .Where(w => w.IsDefault && w.IsActive)
                .Select(w => new WarehouseInfo(w.Id, w.Code, w.Name, w.IsDefault, w.IsActive, w.BranchId))
                .FirstOrDefaultAsync(cancellationToken);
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
