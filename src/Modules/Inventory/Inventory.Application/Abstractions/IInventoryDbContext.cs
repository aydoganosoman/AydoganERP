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
    DbSet<StockMovement> StockMovements { get; }
    DbSet<BarcodeSequence> BarcodeSequences { get; }
    DbSet<Inventory.Domain.Entities.SerialInventory> SerialInventories { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
