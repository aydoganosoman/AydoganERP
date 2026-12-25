using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Data.Seed;

namespace SystemReference.Infrastructure.Data;

public class SystemReferenceDbContext : DbContext, ISystemReferenceDbContext
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<UnitCode> UnitCodes => Set<UnitCode>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<TaxOffice> TaxOffices => Set<TaxOffice>();
    public DbSet<VatExemptionCode> VatExemptionCodes => Set<VatExemptionCode>();
    public DbSet<WithholdingCode> WithholdingCodes => Set<WithholdingCode>();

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

        modelBuilder.Entity<UnitCode>(entity =>
        {
            entity.ToTable("unit_codes", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.HasData(UnitCodeSeed.All());
        });

        modelBuilder.Entity<Currency>(entity =>
        {
            entity.ToTable("currencies", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(3);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Symbol).HasMaxLength(10).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.HasData(CurrencySeed.All());
        });

        modelBuilder.Entity<TaxOffice>(entity =>
        {
            entity.ToTable("tax_offices", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CityPlateCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.CityName).HasMaxLength(100).IsRequired();
            entity.HasIndex(e => e.CityPlateCode);
            entity.HasData(TaxOfficeSeed.All());
        });

        modelBuilder.Entity<VatExemptionCode>(entity =>
        {
            entity.ToTable("vat_exemption_codes", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.Name).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Group).HasMaxLength(20).IsRequired();
            entity.HasData(VatExemptionCodeSeed.All());
        });

        modelBuilder.Entity<WithholdingCode>(entity =>
        {
            entity.ToTable("withholding_codes", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.Name).HasMaxLength(300).IsRequired();
            entity.Property(e => e.RatePercent).HasPrecision(5, 2);
            entity.HasData(WithholdingCodeSeed.All());
        });
    }
}
