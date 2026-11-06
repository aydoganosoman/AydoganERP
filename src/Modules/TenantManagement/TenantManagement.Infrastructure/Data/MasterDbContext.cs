using Microsoft.EntityFrameworkCore;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Infrastructure.Data;

public class MasterDbContext : DbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public MasterDbContext(DbContextOptions<MasterDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        const string schema = "master";

        // Map Tenant
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Subdomain).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CustomDomain).HasMaxLength(150);
            entity.Property(e => e.Plan).HasMaxLength(50).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasIndex(e => e.Subdomain).IsUnique();
            entity.HasIndex(e => e.CustomDomain)
                .IsUnique()
                .HasFilter("custom_domain IS NOT NULL");
        });
    }
}
