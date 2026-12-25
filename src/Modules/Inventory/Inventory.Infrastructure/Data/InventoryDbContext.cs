using System.Data.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Inventory.Infrastructure.Data;

public class InventoryDbContext : TenantDbContext, IInventoryDbContext, IInboxDbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductUnit> ProductUnits => Set<ProductUnit>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<SerialInventory> SerialInventories => Set<SerialInventory>();
    public DbSet<BarcodeSequence> BarcodeSequences => Set<BarcodeSequence>();
    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public Task LockDocumentAsync(Guid sourceId, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({sourceId.ToString()}, 0))", cancellationToken);

    // In id order, so two documents sharing products cannot deadlock.
    public Task LockProductsAsync(Guid[] productIds, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM inventory.products WHERE \"Id\" = ANY({productIds}) ORDER BY \"Id\" FOR UPDATE", cancellationToken);

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public InventoryDbContext(DbContextOptions<InventoryDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // No tenant column and no row-level security: message ids are globally unique.
        modelBuilder.ConfigureInbox("inventory");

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
            entity.Ignore(e => e.Barcode);
            entity.HasMany(e => e.Units).WithOne().HasForeignKey(u => u.ProductId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Barcodes).WithOne().HasForeignKey(b => b.ProductId).OnDelete(DeleteBehavior.Cascade);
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

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("stock_movements", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.UnitCode).HasMaxLength(10);
            entity.Property(e => e.UnitQuantity).HasPrecision(18, 4);
            entity.Property(e => e.MovementType).IsRequired();
            entity.Property(e => e.ReferenceDocument).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.MovedAt).IsRequired();
            entity.Property(e => e.SourceType).HasMaxLength(30);
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            // One document posts at most one movement per product, so a retry or a second issue cannot double the stock.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SourceType, e.SourceId, e.ProductId })
                .IsUnique()
                .HasFilter("\"SourceId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ProductId, e.MovedAt });
        });

        modelBuilder.Entity<StockDocument>(entity =>
        {
            entity.ToTable("stock_documents", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.SourceType).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Reference).HasMaxLength(100);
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
            entity.Property(e => e.SerialNumber).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SerialNumber }).IsUnique();
        });
    }
}
