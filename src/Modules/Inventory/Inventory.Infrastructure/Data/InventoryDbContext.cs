using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Data;

public class InventoryDbContext : TenantDbContext
{
    public DbSet<Product> Products => Set<Product>();

    public InventoryDbContext(DbContextOptions<InventoryDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Map Product entity
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products", "inventory"); // Schema: inventory

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Sku).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Price).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.StockQuantity).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();

            // Sku must be unique per tenant
            entity.HasIndex(e => new { e.TenantId, e.Sku }).IsUnique();
        });
    }
}
