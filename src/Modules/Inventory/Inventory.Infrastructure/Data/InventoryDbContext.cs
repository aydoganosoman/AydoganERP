using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Data;

public class InventoryDbContext : TenantDbContext, IInventoryDbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<SerialInventory> SerialInventories => Set<SerialInventory>();

    public InventoryDbContext(DbContextOptions<InventoryDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Sku).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.Name2).HasMaxLength(150);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Brand).HasMaxLength(100);
            entity.Property(e => e.Gtip).HasMaxLength(12);
            entity.Property(e => e.PurchasePrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.SalesPrice).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.Currency).IsRequired();
            entity.Property(e => e.PurchaseVatRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.SalesVatRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.VatExemptionCode).HasMaxLength(10);
            entity.Property(e => e.WithholdingCode).HasMaxLength(10);
            entity.Property(e => e.StockQuantity).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();

            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Sku }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Barcode })
                .IsUnique()
                .HasFilter("\"Barcode\" IS NOT NULL");
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("stock_movements", "inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProductId).IsRequired();
            entity.Property(e => e.Quantity).IsRequired();
            entity.Property(e => e.MovementType).IsRequired();
            entity.Property(e => e.ReferenceDocument).HasMaxLength(100);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.MovedAt).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.CompanyId).IsRequired();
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
