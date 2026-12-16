using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using EInvoice.Application;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Infrastructure.Data;

public class EInvoiceDbContext : TenantDbContext, IEInvoiceDbContext
{
    public const string Schema = "einvoice";

    public DbSet<EInvoiceSubmission> Submissions => Set<EInvoiceSubmission>();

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
    }
}
