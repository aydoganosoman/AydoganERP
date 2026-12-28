using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Infrastructure.Data;

public class MasterDbContext : DbContext, IDefaultOutboxDbContext, IDefaultInboxDbContext, ITenantManagementDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantBillingProfile> TenantBillingProfiles => Set<TenantBillingProfile>();
    public DbSet<TenantFeature> TenantFeatures => Set<TenantFeature>();
    public DbSet<TenantLicenseEvent> TenantLicenseEvents => Set<TenantLicenseEvent>();
    public DbSet<TenantBillingRecord> TenantBillingRecords => Set<TenantBillingRecord>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<CompanyEInvoiceSettings> EInvoiceSettings => Set<CompanyEInvoiceSettings>();
    public DbSet<NavigationGroup> NavigationGroups => Set<NavigationGroup>();
    public DbSet<NavigationModule> NavigationModules => Set<NavigationModule>();
    public DbSet<TenantNavigationOverride> TenantNavigationOverrides => Set<TenantNavigationOverride>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public void EnqueueOutboxMessage<TMessage>(TMessage message) where TMessage : class =>
        OutboxMessages.Add(OutboxMessage.Create(message));

    public MasterDbContext(DbContextOptions<MasterDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        const string schema = "master";

        modelBuilder.ConfigureOutbox(schema);
        modelBuilder.ConfigureInbox(schema);

        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("companies", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(250).IsRequired();
            entity.Property(e => e.ShortName).HasMaxLength(100);
            entity.Property(e => e.TradeRegisterNo).HasMaxLength(50);
            entity.Property(e => e.TradeRegisterTitle).HasMaxLength(250);
            entity.Property(e => e.MersisNo).HasMaxLength(50);
            entity.Property(e => e.TapdkNo).HasMaxLength(50);
            entity.Property(e => e.HeadquartersAddress).HasMaxLength(500);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.Capital).HasPrecision(18, 2);
            entity.Property(e => e.TaxNumber).HasMaxLength(20);
            entity.Property(e => e.TaxOffice).HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.Fax).HasMaxLength(30);
            entity.Property(e => e.Website).HasMaxLength(250);
            entity.Property(e => e.AddressLine).HasMaxLength(500);

            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.Name }).IsUnique();
            entity.HasIndex(e => e.TenantId).IsUnique().HasFilter("\"IsDefault\"");
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("branches", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Type).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.IsDefault).IsRequired();
            entity.Property(e => e.AddressLine).HasMaxLength(500);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.ManagerName).HasMaxLength(150);
            entity.Property(e => e.DefaultCashAccountId);
            entity.Property(e => e.Version).IsRequired().HasDefaultValue(1L);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Ignore(e => e.IsActive);

            entity.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Code }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId }).IsUnique().HasFilter("\"IsDefault\"");
        });

        modelBuilder.Entity<CompanyEInvoiceSettings>(entity =>
        {
            entity.ToTable("company_einvoice_settings", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Username).HasMaxLength(150).IsRequired();
            entity.Property(e => e.EncryptedPassword).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.ConnectorGuid).HasMaxLength(100);
            entity.HasIndex(e => e.CompanyId).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        // Map Tenant
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Subdomain).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CustomDomain).HasMaxLength(150);
            entity.Property(e => e.Plan).HasMaxLength(50).IsRequired().HasDefaultValue("Basic");
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.UserLimitOverride);
            entity.Property(e => e.CompanyLimitOverride);
            entity.Property(e => e.StorageQuotaMbOverride);
            entity.Property(e => e.MonthlyEInvoiceLimitOverride);
            entity.Ignore(e => e.UserLimit);
            entity.Ignore(e => e.CompanyLimit);
            entity.Ignore(e => e.StorageQuotaMb);
            entity.Ignore(e => e.MonthlyEInvoiceLimit);
            entity.Property(e => e.LicenseStatus).IsRequired().HasDefaultValue(LicenseStatus.Active).HasSentinel((LicenseStatus)(-1));
            entity.Property(e => e.LicenseStartsAt);
            entity.Property(e => e.LicenseEndsAt);
            entity.Property(e => e.TrialEndsAt);
            entity.Property(e => e.GracePeriodDays).IsRequired().HasDefaultValue(7).HasSentinel(-1);
            entity.Property(e => e.SuspensionReason).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(e => e.Subdomain).IsUnique();
            entity.HasIndex(e => e.CustomDomain)
                .IsUnique()
                .HasFilter("\"CustomDomain\" IS NOT NULL");
            entity.HasIndex(e => e.LicenseEndsAt);

            entity.HasOne(e => e.BillingProfile)
                .WithOne()
                .HasForeignKey<TenantBillingProfile>(b => b.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TenantBillingProfile>(entity =>
        {
            entity.ToTable("tenant_billing_profiles", schema);
            entity.HasKey(e => e.TenantId);
            entity.Property(e => e.TenantId).ValueGeneratedNever();
            entity.Property(e => e.LegalTitle).HasMaxLength(250).IsRequired();
            entity.Property(e => e.TaxNumber).HasMaxLength(20);
            entity.Property(e => e.TaxOffice).HasMaxLength(100);
            entity.Property(e => e.MersisNo).HasMaxLength(50);
            entity.Property(e => e.TradeRegisterNo).HasMaxLength(50);
            entity.Property(e => e.EInvoiceAlias).HasMaxLength(200);
            entity.Property(e => e.Country).HasMaxLength(100).IsRequired().HasDefaultValue("Türkiye");
            entity.Property(e => e.PostalCode).HasMaxLength(20);
            entity.Property(e => e.AddressLine).HasMaxLength(500);
            entity.Property(e => e.ContactName).HasMaxLength(150);
            entity.Property(e => e.BillingEmail).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.BillingCurrency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ContractNo).HasMaxLength(100);
            entity.Property(e => e.AdminNotes).HasMaxLength(1000);
            entity.Property(e => e.UpdatedAt).IsRequired().HasDefaultValueSql("now()");
            entity.Ignore(e => e.IsComplete);

            entity.HasIndex(e => e.TaxNumber);
        });

        modelBuilder.Entity<TenantFeature>(entity =>
        {
            entity.ToTable("tenant_features", schema);
            entity.HasKey(e => new { e.TenantId, e.FeatureKey });
            entity.Property(e => e.FeatureKey).HasMaxLength(100).IsRequired();
            entity.Property(e => e.IsEnabled).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired().HasDefaultValueSql("now()");
            entity.Property(e => e.UpdatedBy).HasMaxLength(150);

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TenantLicenseEvent>(entity =>
        {
            entity.ToTable("tenant_license_events", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.EventType).HasMaxLength(60).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(300).IsRequired();
            entity.Property(e => e.OldValue).HasMaxLength(250);
            entity.Property(e => e.NewValue).HasMaxLength(250);
            entity.Property(e => e.Note).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(e => new { e.TenantId, e.CreatedAt });
            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TenantBillingRecord>(entity =>
        {
            entity.ToTable("tenant_billing_records", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.VatRate).HasPrecision(5, 2);
            entity.Property(e => e.TotalAmount).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.InvoiceNumber).HasMaxLength(50);
            entity.Property(e => e.Ettn).HasMaxLength(50);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired().HasDefaultValueSql("now()");

            entity.HasIndex(e => new { e.TenantId, e.PeriodEnd });
            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NavigationGroup>(entity =>
        {
            entity.ToTable("navigation_groups", schema);
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(NavigationKeys.MaxKeyLength);
            entity.Property(e => e.Name).HasMaxLength(NavigationKeys.MaxNameLength).IsRequired();
            entity.Property(e => e.Icon).HasMaxLength(NavigationKeys.MaxIconLength);
            entity.Property(e => e.DisplayOrder).IsRequired();
            entity.Property(e => e.IsVisible).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.UpdatedBy).HasMaxLength(150);

            entity.HasIndex(e => e.DisplayOrder);
        });

        modelBuilder.Entity<NavigationModule>(entity =>
        {
            entity.ToTable("navigation_modules", schema);
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(NavigationKeys.MaxKeyLength);
            entity.Property(e => e.GroupKey).HasMaxLength(NavigationKeys.MaxKeyLength).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(NavigationKeys.MaxNameLength).IsRequired();
            entity.Property(e => e.Route).HasMaxLength(NavigationKeys.MaxRouteLength);
            entity.Property(e => e.Icon).HasMaxLength(NavigationKeys.MaxIconLength);
            entity.Property(e => e.DisplayOrder).IsRequired();
            entity.Property(e => e.IsVisible).IsRequired();
            entity.Property(e => e.RequiredFeatureKey).HasMaxLength(NavigationKeys.MaxFeatureKeyLength);
            entity.Property(e => e.RequiredPermission).HasMaxLength(NavigationKeys.MaxPermissionLength);
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.UpdatedBy).HasMaxLength(150);

            entity.HasOne<NavigationGroup>()
                .WithMany()
                .HasForeignKey(e => e.GroupKey)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.GroupKey, e.DisplayOrder });
        });

        modelBuilder.Entity<TenantNavigationOverride>(entity =>
        {
            entity.ToTable("tenant_navigation_overrides", schema);
            entity.HasKey(e => new { e.TenantId, e.ModuleKey });
            entity.Property(e => e.ModuleKey).HasMaxLength(NavigationKeys.MaxKeyLength).IsRequired();
            entity.Property(e => e.GroupKey).HasMaxLength(NavigationKeys.MaxKeyLength);
            entity.Property(e => e.IsVisible);
            entity.Property(e => e.DisplayOrder);
            entity.Property(e => e.UpdatedAt).IsRequired();
            entity.Property(e => e.UpdatedBy).HasMaxLength(150);
            entity.Ignore(e => e.IsEmpty);

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<NavigationModule>()
                .WithMany()
                .HasForeignKey(e => e.ModuleKey)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.ApplyMasterDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
