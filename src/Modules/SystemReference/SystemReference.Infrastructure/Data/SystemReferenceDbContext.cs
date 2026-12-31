using BuildingBlocks.Infrastructure.Data;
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
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Gs1CountryPrefix> Gs1CountryPrefixes => Set<Gs1CountryPrefix>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Bank> Banks => Set<Bank>();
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

        modelBuilder.Entity<Country>(entity =>
        {
            entity.ToTable("countries", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(2);
            entity.Property(e => e.Iso3).HasMaxLength(3).IsRequired();
            entity.Property(e => e.NumericCode).HasMaxLength(3).IsRequired();
            entity.Property(e => e.NameTr).HasMaxLength(100).IsRequired();
            entity.Property(e => e.NameEn).HasMaxLength(100).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.HasIndex(e => e.Iso3).IsUnique();
            entity.HasData(CountrySeed.All());
        });

        modelBuilder.Entity<Gs1CountryPrefix>(entity =>
        {
            entity.ToTable("gs1_country_prefixes", schema);
            entity.HasKey(e => new { e.PrefixStart, e.PrefixEnd });
            entity.Property(e => e.CountryCode).HasMaxLength(2).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(150);
            entity.HasOne(e => e.Country)
                .WithMany()
                .HasForeignKey(e => e.CountryCode)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(e => new { e.PrefixStart, e.PrefixEnd });
            entity.HasIndex(e => e.CountryCode);
            entity.HasData(Gs1CountryPrefixSeed.All());
        });

        modelBuilder.Entity<ExchangeRate>(entity =>
        {
            entity.ToTable("exchange_rates", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(e => e.Source).HasMaxLength(20).IsRequired();
            entity.Property(e => e.ForexBuying).HasColumnType("numeric(18,6)");
            entity.Property(e => e.ForexSelling).HasColumnType("numeric(18,6)");
            entity.Property(e => e.BanknoteBuying).HasColumnType("numeric(18,6)");
            entity.Property(e => e.BanknoteSelling).HasColumnType("numeric(18,6)");
            entity.Property(e => e.FetchedAtUtc).IsRequired();
            entity.Ignore(e => e.PerUnitForexBuying);
            entity.Ignore(e => e.PerUnitForexSelling);
            entity.Ignore(e => e.PerUnitBanknoteBuying);
            entity.Ignore(e => e.PerUnitBanknoteSelling);

            entity.HasIndex(e => new { e.RateDate, e.CurrencyCode, e.Source }).IsUnique();
            entity.HasIndex(e => new { e.CurrencyCode, e.RateDate });
        });

        modelBuilder.Entity<Bank>(entity =>
        {
            entity.ToTable("banks", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(10);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.AcquirerId).HasMaxLength(16);
            entity.Property(e => e.CardNetwork).HasMaxLength(40);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.HasIndex(e => e.Kind);
            entity.HasData(BankSeed.All());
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

        modelBuilder.ApplySystemReferenceDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
