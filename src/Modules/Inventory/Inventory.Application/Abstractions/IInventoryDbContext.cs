using System.Data.Common;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Inventory.Application.Abstractions;

public interface IInventoryDbContext
{
    DbSet<Product> Products { get; }
    DbSet<ProductUnit> ProductUnits { get; }
    DbSet<ProductBarcode> ProductBarcodes { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<BarcodeSequence> BarcodeSequences { get; }
    DbSet<StockDocument> StockDocuments { get; }
    DbSet<Inventory.Domain.Entities.SerialInventory> SerialInventories { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }
    /// <summary>Makes requests about one document take turns until the transaction ends.</summary>
    Task LockDocumentAsync(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the product rows until the transaction ends, so two movements of one product cannot overwrite each other's
    /// balance. Call before loading them.
    /// </summary>
    Task LockProductsAsync(Guid[] productIds, CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
