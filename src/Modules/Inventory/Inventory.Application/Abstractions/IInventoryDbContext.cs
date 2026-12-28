using System.Data.Common;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Inventory.Application.Abstractions;

public interface IInventoryDbContext
{
    DbSet<Product> Products { get; }
    DbSet<Brand> Brands { get; }
    DbSet<PriceList> PriceLists { get; }
    DbSet<ProductPrice> ProductPrices { get; }
    DbSet<ProductUnit> ProductUnits { get; }
    DbSet<ProductBarcode> ProductBarcodes { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<WarehouseLocation> WarehouseLocations { get; }
    DbSet<WarehouseStock> WarehouseStocks { get; }
    DbSet<StockLot> StockLots { get; }
    DbSet<StockVoucher> StockVouchers { get; }
    DbSet<StockVoucherLine> StockVoucherLines { get; }
    DbSet<StockVoucherSequence> StockVoucherSequences { get; }
    DbSet<StockCount> StockCounts { get; }
    DbSet<StockCountLine> StockCountLines { get; }
    DbSet<StockReservation> StockReservations { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<BarcodeSequence> BarcodeSequences { get; }
    DbSet<StockDocument> StockDocuments { get; }
    DbSet<BranchSnapshot> BranchSnapshots { get; }
    DbSet<Inventory.Domain.Entities.SerialInventory> SerialInventories { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }
    Guid? CurrentTenantId { get; }
    Guid? CurrentCompanyId { get; }
    Guid? CurrentBranchId { get; }
    Task<T> ExecuteWithCompanyBranchScopeAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);
    Task ExecuteWithCompanyBranchScopeAsync(Func<Task> action, CancellationToken cancellationToken = default);
    /// <summary>Enqueues an integration event into inventory.outbox_messages inside the current transaction.</summary>
    void AddOutboxEvent(object integrationEvent);
    /// <summary>Makes requests about one document take turns until the transaction ends.</summary>
    Task LockDocumentAsync(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the product rows until the transaction ends, so two movements of one product cannot overwrite each other's
    /// balance. Call before loading them.
    /// </summary>
    Task LockProductsAsync(Guid[] productIds, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the warehouse stock rows in deterministic (WarehouseId, ProductId) order until the transaction ends.
    /// </summary>
    Task LockWarehouseStocksAsync(Guid[] warehouseIds, Guid[] productIds, CancellationToken cancellationToken);

    /// <summary>Allocates the next atomic voucher number for the prefix and year (e.g. TRF-2026-000001).</summary>
    Task<string> NextVoucherNumberAsync(string prefix, int year, CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
