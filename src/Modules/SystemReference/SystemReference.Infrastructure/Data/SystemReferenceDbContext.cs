using Microsoft.EntityFrameworkCore;
using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Data;

public class SystemReferenceDbContext : DbContext
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<District> Districts => Set<District>();

    public SystemReferenceDbContext(DbContextOptions<SystemReferenceDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        const string schema = "system";

        // Map City
        modelBuilder.Entity<City>(entity =>
        {
            entity.ToTable("cities", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.PlateCode).HasMaxLength(10).IsRequired();

            entity.HasIndex(e => e.PlateCode).IsUnique();
        });

        // Map District
        modelBuilder.Entity<District>(entity =>
        {
            entity.ToTable("districts", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();

            entity.HasOne(e => e.City)
                .WithMany()
                .HasForeignKey(e => e.CityId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
