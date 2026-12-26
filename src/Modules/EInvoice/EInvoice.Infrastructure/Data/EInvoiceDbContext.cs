using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using EInvoice.Application.Abstractions;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Infrastructure.Data;

public class EInvoiceDbContext : TenantDbContext, IEInvoiceDbContext
{
    public const string Schema = "einvoice";

    public DbSet<EInvoiceSubmission> Submissions => Set<EInvoiceSubmission>();
    public DbSet<IncomingInvoice> IncomingInvoices => Set<IncomingInvoice>();
    public DbSet<InboxSync> InboxSyncs => Set<InboxSync>();
    public DbSet<IncomingDespatch> IncomingDespatches => Set<IncomingDespatch>();
    public DbSet<DespatchAnswerRecord> DespatchAnswers => Set<DespatchAnswerRecord>();

    public EInvoiceDbContext(DbContextOptions<EInvoiceDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EInvoiceSubmission>(entity =>
        {
            entity.ToTable("submissions", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProviderKey).HasMaxLength(50).IsRequired();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ProviderStatus).HasMaxLength(1000);
            entity.Property(e => e.ProviderReference).HasMaxLength(200);
            entity.Property(e => e.Detail).HasMaxLength(1000);

            // One journey per invoice; retries reuse it.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceId }).IsUnique();
            entity.HasIndex(e => e.Ettn).IsUnique();
            entity.HasIndex(e => e.NextAttemptAt).HasFilter("\"NextAttemptAt\" IS NOT NULL");
        });

        modelBuilder.Entity<IncomingInvoice>(entity =>
        {
            entity.ToTable("incoming_invoices", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProviderKey).HasMaxLength(50).IsRequired();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Profile).HasMaxLength(50).IsRequired();
            entity.Property(e => e.InvoiceTypeCode).HasMaxLength(50);
            entity.Property(e => e.SenderTaxNumber).HasMaxLength(11).IsRequired();
            entity.Property(e => e.SenderName).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasPrecision(18, 6);
            entity.Property(e => e.TaxExclusiveAmount).HasPrecision(18, 2);
            entity.Property(e => e.TaxTotal).HasPrecision(18, 2);
            entity.Property(e => e.PayableAmount).HasPrecision(18, 2);
            entity.Property(e => e.ProviderStatus).HasMaxLength(200);
            entity.Property(e => e.Detail).HasMaxLength(1000);
            entity.Property(e => e.AnswerReason).HasMaxLength(500);
            entity.HasIndex(e => e.PurchaseInvoiceId).HasFilter("\"PurchaseInvoiceId\" IS NOT NULL");
            entity.Ignore(e => e.IsCommercial);
            entity.Ignore(e => e.AnswerDeadline);

            // The sync reads the same invoices again; the ETTN tells them apart.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Ettn }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceivedAt });
        });

        modelBuilder.Entity<IncomingDespatch>(entity =>
        {
            entity.ToTable("incoming_despatches", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProviderKey).HasMaxLength(50).IsRequired();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50).IsRequired();
            entity.Property(e => e.SenderTaxNumber).HasMaxLength(11).IsRequired();
            entity.Property(e => e.SenderName).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ProviderStatus).HasMaxLength(200);
            entity.Property(e => e.ReceiptNote).HasMaxLength(500);
            entity.Property(e => e.ReceiptReference).HasMaxLength(100);
            entity.Property(e => e.StockVoucherId);
            entity.HasIndex(e => e.StockVoucherId).HasFilter("\"StockVoucherId\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Ettn }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.ReceivedAt });
        });

        modelBuilder.Entity<DespatchAnswerRecord>(entity =>
        {
            entity.ToTable("despatch_answers", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Number).HasMaxLength(50);
            entity.Property(e => e.Note).HasMaxLength(2000);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DespatchId });

            // Kept with the answer as one JSON array; they are only ever read and written with it.
            entity.OwnsMany(e => e.Lines, line =>
            {
                line.ToJson("Lines");
            });
        });

        modelBuilder.Entity<InboxSync>(entity =>
        {
            entity.ToTable("inbox_syncs", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ProviderKey).HasMaxLength(50);
            entity.Property(e => e.LastError).HasMaxLength(1000);
            entity.Property(e => e.DespatchError).HasMaxLength(1000);

            // One per company.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId }).IsUnique();
        });

        modelBuilder.ApplyEInvoiceDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
