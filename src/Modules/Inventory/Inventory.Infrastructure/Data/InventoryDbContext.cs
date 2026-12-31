using System.Data.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Inventory.Infrastructure.Data;

public class InventoryDbContext : TenantDbContext, IInventoryDbContext, IInboxDbContext, IOutboxDbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();
    public DbSet<ProductUnit> ProductUnits => Set<ProductUnit>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseLocation> WarehouseLocations => Set<WarehouseLocation>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<StockLot> StockLots => Set<StockLot>();
    public DbSet<StockVoucher> StockVouchers => Set<StockVoucher>();
    public DbSet<StockVoucherLine> StockVoucherLines => Set<StockVoucherLine>();
    public DbSet<StockVoucherSequence> StockVoucherSequences => Set<StockVoucherSequence>();
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    public DbSet<StockCountLine> StockCountLines => Set<StockCountLine>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<SerialInventory> SerialInventories => Set<SerialInventory>();
    public DbSet<BarcodeSequence> BarcodeSequences => Set<BarcodeSequence>();
    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    public DbSet<BranchSnapshot> BranchSnapshots => Set<BranchSnapshot>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public Guid? CurrentTenantId => _tenantContext.TenantId;
    public Guid? CurrentCompanyId => _tenantContext.CompanyId;
    public Guid? CurrentBranchId => _tenantContext.BranchId;

    public void AddOutboxEvent(object integrationEvent) => OutboxMessages.Add(OutboxMessage.Create(integrationEvent));

    public Task LockDocumentAsync(Guid sourceId, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({sourceId.ToString()}, 0))", cancellationToken);

    // In id order, so two documents sharing products cannot deadlock.
    public Task LockProductsAsync(Guid[] productIds, CancellationToken cancellationToken) =>
        productIds.Length == 0
            ? Task.CompletedTask
            : Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM inventory.products WHERE \"Id\" = ANY({productIds.Distinct().OrderBy(id => id).ToArray()}) ORDER BY \"Id\" FOR UPDATE", cancellationToken);

    public Task LockWarehouseStocksAsync(Guid[] warehouseIds, Guid[] productIds, CancellationToken cancellationToken)
    {
        if (warehouseIds.Length == 0 || productIds.Length == 0)
        {
            return Task.CompletedTask;
        }

        var orderedWarehouses = warehouseIds.Distinct().OrderBy(id => id).ToArray();
        var orderedProducts = productIds.Distinct().OrderBy(id => id).ToArray();
        return Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM inventory.warehouse_stocks WHERE \"WarehouseId\" = ANY({orderedWarehouses}) AND \"ProductId\" = ANY({orderedProducts}) ORDER BY \"WarehouseId\", \"ProductId\" FOR UPDATE",
            cancellationToken);
    }

    public async Task<string> NextVoucherNumberAsync(string prefix, int year, CancellationToken cancellationToken)
    {
        var transaction = CurrentDbTransaction
            ?? throw new InvalidOperationException("Voucher number allocation requires an active transaction.");
        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        const string sql = """
            INSERT INTO inventory.stock_voucher_sequences AS s ("Id", "TenantId", "CompanyId", "Prefix", "Year", "LastValue")
            VALUES (gen_random_uuid(),
                    NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
                    NULLIF(current_setting('app.current_company_id', true), '')::uuid,
                    @prefix, @year, 1)
            ON CONFLICT ("TenantId", "CompanyId", "Prefix", "Year") DO UPDATE SET "LastValue" = s."LastValue" + 1
            RETURNING "LastValue"
            """;

        await using var command = new NpgsqlCommand(sql, connection, (NpgsqlTransaction)transaction);
        command.Parameters.AddWithValue("prefix", prefix);
        command.Parameters.AddWithValue("year", year);
        var next = (long)(await command.ExecuteScalarAsync(cancellationToken))!;
        return $"{prefix}-{year}-{next:D6}";
    }

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public InventoryDbContext(DbContextOptions<InventoryDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // No tenant column and no row-level security: message ids are globally unique and background outbox reads all companies.
        modelBuilder.ConfigureInbox("inventory");
        modelBuilder.ConfigureOutbox("inventory");

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Sku).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Name2).HasMaxLength(150);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Brand).HasMaxLength(100);
            entity.Property(e => e.Gtip).HasMaxLength(12);
            entity.Property(e => e.OriginCountryCode).HasMaxLength(2);
            entity.Property(e => e.OriginCountryName).HasMaxLength(100);
            entity.Property(e => e.PurchasePrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.SalesPrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.PurchaseVatRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.SalesVatRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.VatExemptionCode).HasMaxLength(10);
            entity.Property(e => e.WithholdingCode).HasMaxLength(10);
            entity.Property(e => e.StockQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Sku }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.BrandId });
            entity.HasIndex(e => new { e.CompanyId, e.OriginCountryCode });
            entity.HasOne<Brand>().WithMany().HasForeignKey(e => e.BrandId).OnDelete(DeleteBehavior.SetNull);
            entity.Ignore(e => e.Barcode);
            entity.HasMany(e => e.Units).WithOne().HasForeignKey(u => u.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Barcodes).WithOne().HasForeignKey(b => b.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Prices).WithOne().HasForeignKey(pr => pr.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.ToTable("brands", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(Brand.MaxNameLength).IsRequired();
            entity.Property(e => e.Code).HasMaxLength(Brand.MaxCodeLength);
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Name }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code })
                .IsUnique()
                .HasFilter("\"Code\" IS NOT NULL");
        });

        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.ToTable("price_lists", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(PriceList.MaxCodeLength).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(PriceList.MaxNameLength).IsRequired();
            entity.Property(e => e.Direction).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.PriceIncludesVat).IsRequired();
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.SortOrder).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Direction, e.Currency })
                .IsUnique()
                .HasFilter("\"IsDefault\" = true");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Direction, e.SortOrder });
        });

        modelBuilder.Entity<ProductPrice>(entity =>
        {
            entity.ToTable("product_prices", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.PriceName).HasMaxLength(ProductPrice.MaxPriceNameLength).IsRequired();
            entity.Property(e => e.Direction).IsRequired();
            entity.Property(e => e.Amount).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.PriceIncludesVat).IsRequired();
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.MinQuantity).HasPrecision(18, 4);
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<ProductUnit>().WithMany().HasForeignKey(e => e.ProductUnitId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<PriceList>().WithMany().HasForeignKey(e => e.PriceListId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ProductId, e.Direction, e.UnitCode });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.PriceListId });
        });

        modelBuilder.Entity<ProductUnit>(entity =>
        {
            entity.ToTable("product_units", "inventory");
            entity.HasKey(e => e.Id);
            // Ids are chosen by the domain; without this EF takes a new child with a set id for an existing row.
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Multiplier).HasPrecision(18, 6).IsRequired();
            entity.Property(e => e.SalesPrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.PurchasePrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.ProductId, e.UnitCode }).IsUnique();
        });

        modelBuilder.Entity<ProductBarcode>(entity =>
        {
            entity.ToTable("product_barcodes", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Value).HasMaxLength(Product.MaxBarcodeLength).IsRequired();
            entity.Property(e => e.Symbology).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();
            entity.HasOne<ProductUnit>().WithMany().HasForeignKey(e => e.ProductUnitId).OnDelete(DeleteBehavior.Cascade);

            // A scan must find one product and one unit within the company.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Value }).IsUnique();
        });

        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.ToTable("product_images", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.ObjectKey).HasMaxLength(500).IsRequired();
            entity.Property(e => e.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.SizeBytes).IsRequired();
            entity.Property(e => e.IsPrimary).IsRequired();
            entity.Property(e => e.SortOrder).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Product>().WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ProductId, e.SortOrder });
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("warehouses", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Type).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.District).HasMaxLength(100);
            entity.Property(e => e.CityId);
            entity.Property(e => e.DistrictId);
            entity.Property(e => e.Latitude).HasPrecision(9, 6);
            entity.Property(e => e.Longitude).HasPrecision(9, 6);
            entity.Property(e => e.AddressLine).HasMaxLength(500);
            entity.Property(e => e.PostalCode).HasMaxLength(10);
            entity.Property(e => e.ManagerName).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.UseLocations).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.BranchId })
                .IsUnique()
                .HasFilter("\"IsDefault\" = true");
        });

        modelBuilder.Entity<BranchSnapshot>(entity =>
        {
            entity.ToTable("branch_snapshots", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.Version).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code });
        });

        modelBuilder.Entity<WarehouseLocation>(entity =>
        {
            entity.ToTable("warehouse_locations", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.Code).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Type).IsRequired();
            entity.Property(e => e.Barcode).HasMaxLength(64);
            entity.Property(e => e.IsPickable).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.Latitude).HasPrecision(9, 6);
            entity.Property(e => e.Longitude).HasPrecision(9, 6);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WarehouseLocation>().WithMany().HasForeignKey(e => e.ParentLocationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.Code }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Barcode })
                .IsUnique()
                .HasFilter("\"Barcode\" IS NOT NULL");
        });

        modelBuilder.Entity<StockLot>(entity =>
        {
            entity.ToTable("stock_lots", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.LotNumber).HasMaxLength(60).IsRequired();
            entity.Property(e => e.OnHandQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.ReservedQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.UnitCost).HasPrecision(18, 6).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.IsQuarantined).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();
            entity.Ignore(e => e.AvailableQuantity);

            entity.HasOne<Product>().WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WarehouseLocation>().WithMany().HasForeignKey(e => e.LocationId).OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.ProductId, e.LotNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ProductId, e.ExpiryDate })
                .HasFilter("\"ExpiryDate\" IS NOT NULL");
        });

        modelBuilder.Entity<WarehouseStock>(entity =>
        {
            entity.ToTable("warehouse_stocks", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.OnHandQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.ReservedQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.InTransitInQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.MinStockLevel).HasPrecision(18, 4);
            entity.Property(e => e.MaxStockLevel).HasPrecision(18, 4);
            entity.Property(e => e.AverageUnitCost).HasPrecision(18, 6).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Product>().WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.ProductId }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ProductId });
        });

        modelBuilder.Entity<StockVoucher>(entity =>
        {
            entity.ToTable("stock_vouchers", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.VoucherNumber).HasMaxLength(30).IsRequired();
            entity.Property(e => e.VoucherType).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.AutoReceive).IsRequired();
            entity.Property(e => e.VoucherDate).IsRequired();
            entity.Property(e => e.ReasonCode).HasMaxLength(50);
            entity.Property(e => e.ReferenceDocument).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.CancellationReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.TargetWarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.StockVoucherId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.VoucherNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Status, e.VoucherDate });
        });

        modelBuilder.Entity<StockVoucherLine>(entity =>
        {
            entity.ToTable("stock_voucher_lines", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.StockVoucherId).IsRequired();
            entity.Property(e => e.LineNumber).IsRequired();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.UnitCode).HasMaxLength(10);
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.ReceivedQuantity).HasPrecision(18, 4);
            entity.Property(e => e.UnitCost).HasPrecision(18, 6);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.LocationId);
            entity.Property(e => e.TargetLocationId);
            entity.Property(e => e.LotNumber).HasMaxLength(60);
            entity.Property(e => e.ExpiryDate);
            entity.Property(e => e.SerialNumbersJson).HasColumnName("SerialNumbers").HasColumnType("jsonb").IsRequired();
            entity.Ignore(e => e.SerialNumbers);
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.StockVoucherId, e.LineNumber }).IsUnique();
        });

        modelBuilder.Entity<StockVoucherSequence>(entity =>
        {
            entity.ToTable("stock_voucher_sequences", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Prefix).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Year).IsRequired();
            entity.Property(e => e.LastValue).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Prefix, e.Year }).IsUnique();
        });

        modelBuilder.Entity<StockCount>(entity =>
        {
            entity.ToTable("stock_counts", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CountNumber).HasMaxLength(30).IsRequired();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.CountDate).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.CancellationReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.StockCountId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CountNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.Status, e.CountDate });
        });

        modelBuilder.Entity<StockCountLine>(entity =>
        {
            entity.ToTable("stock_count_lines", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.StockCountId).IsRequired();
            entity.Property(e => e.LineNumber).IsRequired();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.SystemQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.CountedQuantity).HasPrecision(18, 4);
            entity.Property(e => e.UnitCost).HasPrecision(18, 6).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();
            entity.Ignore(e => e.VarianceQuantity);

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.StockCountId, e.ProductId }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.StockCountId, e.LineNumber }).IsUnique();
        });

        modelBuilder.Entity<StockReservation>(entity =>
        {
            entity.ToTable("stock_reservations", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.ReferenceType).HasMaxLength(40);
            entity.Property(e => e.ReferenceNumber).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasOne<Warehouse>().WithMany().HasForeignKey(e => e.WarehouseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Product>().WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.ProductId, e.Status });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Status, e.ExpiresAt }).HasFilter("\"ExpiresAt\" IS NOT NULL");
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("stock_movements", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.WarehouseId).IsRequired();
            entity.Property(e => e.LocationId);
            entity.Property(e => e.LotId);
            entity.Property(e => e.SerialNumber).HasMaxLength(100);
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.UnitCode).HasMaxLength(10);
            entity.Property(e => e.UnitQuantity).HasPrecision(18, 4);
            entity.Property(e => e.MovementType).IsRequired();
            entity.Property(e => e.UnitCost).HasPrecision(18, 6);
            entity.Property(e => e.ReasonCode).HasMaxLength(50);
            entity.Property(e => e.BalanceAfter).HasPrecision(18, 4);
            entity.Property(e => e.ReferenceDocument).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.MovedAt).IsRequired();
            entity.Property(e => e.SourceType).HasMaxLength(30);
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            // One document posts at most one movement per warehouse and product, so retries cannot double stock while multi-warehouse lines work.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SourceType, e.SourceId, e.WarehouseId, e.ProductId })
                .IsUnique()
                .HasFilter("\"SourceId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ProductId, e.MovedAt });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.ProductId, e.MovedAt });
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.VoucherId }).HasFilter("\"VoucherId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.LotId }).HasFilter("\"LotId\" IS NOT NULL");
        });

        modelBuilder.Entity<StockDocument>(entity =>
        {
            entity.ToTable("stock_documents", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.SourceType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Reference).HasMaxLength(100);
            entity.Property(e => e.DefaultWarehouseId);
            entity.Property(e => e.LinesJson).HasColumnName("Lines").HasColumnType("jsonb").IsRequired();
            entity.Property(e => e.WarningsJson).HasColumnName("Warnings").HasColumnType("jsonb").IsRequired();
            entity.Ignore(e => e.Lines);
            entity.Ignore(e => e.Warnings);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SourceType, e.SourceId }).IsUnique();
        });

        modelBuilder.Entity<BarcodeSequence>(entity =>
        {
            entity.ToTable("barcode_sequences", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Symbology).IsRequired();
            entity.Property(e => e.Prefix).HasMaxLength(20).IsRequired();
            entity.Property(e => e.LastValue).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Symbology, e.Prefix }).IsUnique();
        });

        modelBuilder.Entity<SerialInventory>(entity =>
        {
            entity.ToTable("serial_inventories", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.LocationId);
            entity.Property(e => e.LotId);
            entity.Property(e => e.SerialNumber).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SerialNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.WarehouseId, e.ProductId }).HasFilter("\"WarehouseId\" IS NOT NULL");
        });

        modelBuilder.ApplyInventoryDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
