using System.Data.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using CompanySettings.Application.Abstractions;
using CompanySettings.Domain.Entities;
using CompanySettings.Infrastructure.Data.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CompanySettings.Infrastructure.Data;

public class CompanySettingsDbContext : TenantDbContext, ICompanySettingsDbContext, IInboxDbContext
{
    public const string Schema = "company_settings";

    public DbSet<CompanyBankAccount> BankAccounts => Set<CompanyBankAccount>();
    public DbSet<DocumentSeries> DocumentSeries => Set<DocumentSeries>();
    public DbSet<DocumentSeriesCounter> DocumentSeriesCounters => Set<DocumentSeriesCounter>();
    public DbSet<CompanyDefaults> CompanyDefaults => Set<CompanyDefaults>();
    public DbSet<CompanyVatRate> VatRates => Set<CompanyVatRate>();
    public DbSet<CodeCounter> CodeCounters => Set<CodeCounter>();
    public DbSet<SystemReportTemplate> SystemReportTemplates => Set<SystemReportTemplate>();
    public DbSet<ReportTemplate> ReportTemplates => Set<ReportTemplate>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public CompanySettingsDbContext(DbContextOptions<CompanySettingsDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureInbox(Schema);

        modelBuilder.Entity<CompanyBankAccount>(entity =>
        {
            entity.ToTable("bank_accounts", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.BankName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.BranchName).HasMaxLength(150);
            entity.Property(e => e.AccountNo).HasMaxLength(50);
            entity.Property(e => e.AccountName).HasMaxLength(150);
            entity.Property(e => e.Iban).HasMaxLength(34).IsRequired();
            entity.Property(e => e.SwiftCode).HasMaxLength(11);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Iban }).IsUnique();
        });

        modelBuilder.Entity<DocumentSeries>(entity =>
        {
            entity.ToTable("document_series", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Prefix).HasMaxLength(3).IsFixedLength().IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DocumentType, e.Prefix }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DocumentType, e.BranchId })
                .IsUnique()
                .AreNullsDistinct(false)
                .HasFilter("\"IsDefault\"");
        });

        modelBuilder.Entity<DocumentSeriesCounter>(entity =>
        {
            entity.ToTable("document_series_counters", Schema);
            entity.HasKey(e => new { e.SeriesId, e.Year });
            entity.Property(e => e.StartNumber).HasDefaultValue(1L);
            entity.HasOne<DocumentSeries>().WithMany().HasForeignKey(e => e.SeriesId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompanyDefaults>(entity =>
        {
            entity.ToTable("company_defaults", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.VatRate).HasPrecision(5, 2);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.NegativeStockPolicy)
                .HasDefaultValue(CompanySettings.Contracts.Enums.NegativeStockPolicy.Warn)
                .HasSentinel((CompanySettings.Contracts.Enums.NegativeStockPolicy)(-1))
                .IsRequired();
            entity.Property(e => e.Ean13Prefix).HasMaxLength(10);
            entity.Property(e => e.LogoObjectKey).HasMaxLength(500);
            entity.Property(e => e.LogoFileName).HasMaxLength(255);
            entity.Property(e => e.LogoContentType).HasMaxLength(100);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId }).IsUnique();
        });

        modelBuilder.Entity<CompanyVatRate>(entity =>
        {
            entity.ToTable("vat_rates", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Rate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.OkcDepartmentNo);
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.SortOrder).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId })
                .IsUnique()
                .HasFilter("\"IsDefault\" = true");
        });

        modelBuilder.Entity<CodeCounter>(entity =>
        {
            entity.ToTable("code_counters", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.CounterType).IsRequired();
            entity.Property(e => e.Prefix).HasMaxLength(20).IsRequired();
            entity.Property(e => e.DigitLength).IsRequired();
            entity.Property(e => e.LastNumber).IsRequired();
            entity.Property(e => e.AutoGenerate).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.CounterType }).IsUnique();
        });

        modelBuilder.Entity<SystemReportTemplate>(entity =>
        {
            entity.ToTable("system_report_templates", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(64).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.DocumentType).IsRequired();
            entity.Property(e => e.PaperSize).HasMaxLength(32).IsRequired();
            entity.Property(e => e.WidthMm).HasPrecision(8, 2).IsRequired();
            entity.Property(e => e.HeightMm).HasPrecision(8, 2).IsRequired();
            entity.Property(e => e.Orientation).HasMaxLength(16).IsRequired();
            entity.Property(e => e.SchemaVersion).HasDefaultValue(1).IsRequired();
            entity.Property(e => e.TemplateJson).HasColumnType("jsonb").IsRequired();
            entity.Property(e => e.IsDefaultForType).IsRequired();
            entity.Property(e => e.SeedOnTenantCreate).HasDefaultValue(true).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true).IsRequired();
            entity.Property(e => e.SortOrder).HasDefaultValue(0).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasData(SystemReportTemplateSeed.All());
        });

        modelBuilder.Entity<ReportTemplate>(entity =>
        {
            entity.ToTable("report_templates", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(64);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.DocumentType).IsRequired();
            entity.Property(e => e.PaperSize).HasMaxLength(32).IsRequired();
            entity.Property(e => e.WidthMm).HasPrecision(8, 2).IsRequired();
            entity.Property(e => e.HeightMm).HasPrecision(8, 2).IsRequired();
            entity.Property(e => e.Orientation).HasMaxLength(16).IsRequired();
            entity.Property(e => e.SchemaVersion).HasDefaultValue(1).IsRequired();
            entity.Property(e => e.TemplateJson).HasColumnType("jsonb").IsRequired();
            entity.Property(e => e.IsSystem).IsRequired();
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true).IsRequired();
            entity.Property(e => e.SortOrder).HasDefaultValue(0).IsRequired();
            entity.Property(e => e.Version).HasDefaultValue(1).IsConcurrencyToken().IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.UpdatedAtUtc).IsRequired();

            entity.HasIndex(e => new { e.CompanyId, e.DocumentType })
                .IsUnique()
                .HasFilter("\"IsDefault\" = true AND \"IsActive\" = true AND \"BranchId\" IS NULL");

            entity.HasIndex(e => new { e.CompanyId, e.BranchId, e.DocumentType })
                .IsUnique()
                .HasFilter("\"IsDefault\" = true AND \"IsActive\" = true AND \"BranchId\" IS NOT NULL");

            entity.HasIndex(e => new { e.CompanyId, e.SourceSystemTemplateId })
                .IsUnique()
                .HasFilter("\"SourceSystemTemplateId\" IS NOT NULL AND \"IsSystem\" = true");

            entity.HasIndex(e => new { e.CompanyId, e.DocumentType, e.IsActive, e.SortOrder });
        });

        modelBuilder.ApplyCompanySettingsDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
