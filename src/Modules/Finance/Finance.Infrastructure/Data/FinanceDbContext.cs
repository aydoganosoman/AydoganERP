using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Infrastructure.Data;

public class FinanceDbContext : TenantDbContext, IFinanceDbContext
{
    private const string Schema = "finance";

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    public FinanceDbContext(DbContextOptions<FinanceDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.CustomerName).HasMaxLength(250);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.SubTotal).HasColumnType("numeric(18,2)");
            entity.Property(e => e.VatTotal).HasColumnType("numeric(18,2)");
            entity.Property(e => e.Total).HasColumnType("numeric(18,2)");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceDate });
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("invoice_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Quantity).HasColumnType("numeric(18,4)");
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,4)");
            entity.Property(e => e.VatRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.LineTotal).HasColumnType("numeric(18,2)");
        });
    }
}
