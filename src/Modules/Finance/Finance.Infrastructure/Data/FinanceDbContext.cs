using System.Data.Common;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Outbox;
using Finance.Contracts.Events;
using Finance.Domain.Events;
using BuildingBlocks.Infrastructure.Data;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage;

namespace Finance.Infrastructure.Data;

public class FinanceDbContext : TenantDbContext, IFinanceDbContext, IOutboxDbContext
{
    private const string Schema = "finance";

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Despatch> Despatches => Set<Despatch>();
    public DbSet<DespatchLine> DespatchLines => Set<DespatchLine>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<SupplierProduct> SupplierProducts => Set<SupplierProduct>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public FinanceDbContext(DbContextOptions<FinanceDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    /// <summary>
    /// Saves, putting the integration event of every domain event raised into the outbox first, so a document and the news
    /// of it commit together.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entity in ChangeTracker.Entries<IEntity>().Select(e => e.Entity).ToList())
        {
            while (entity.DomainEvents.TryTake(out var domainEvent))
            {
                OutboxMessages.Add(ToOutbox(domainEvent));
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    private OutboxMessage ToOutbox(IDomainEvent domainEvent)
    {
        var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("A document event needs a tenant.");
        var companyId = _tenantContext.CompanyId ?? throw new InvalidOperationException("A document event needs a company.");

        return domainEvent switch
        {
            InvoiceIssued(var invoice, var covered) => OutboxMessage.Create(new InvoiceIssuedIntegrationEvent(
                tenantId, companyId, invoice.Id, invoice.DocumentNumber,
                invoice.InvoiceType == InvoiceType.Incoming, invoice.Kind == InvoiceKind.Return, covered,
                TurkeyTime.InstantOf(invoice.InvoiceDate, invoice.IssueTime),
                invoice.Lines.Where(l => l.ProductId.HasValue)
                    .Select(l => new DocumentProductLine(l.ProductId!.Value, l.UnitCode, l.Quantity)).ToList())),
            InvoiceCancelled(var invoice) => OutboxMessage.Create(new InvoiceCancelledIntegrationEvent(
                tenantId, companyId, invoice.Id, invoice.DocumentNumber, DateTime.UtcNow)),
            DespatchIssued(var despatch) => OutboxMessage.Create(new DespatchIssuedIntegrationEvent(
                tenantId, companyId, despatch.Id, despatch.DocumentNumber,
                DateTime.SpecifyKind(despatch.DespatchDate, DateTimeKind.Utc),
                despatch.Lines.Where(l => l.ProductId.HasValue)
                    .Select(l => new DocumentProductLine(l.ProductId!.Value, l.UnitCode, l.Quantity)).ToList())),
            _ => throw new InvalidOperationException($"No integration event for {domainEvent.GetType().Name}.")
        };
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // No tenant column and no row-level security: the background processor publishes every company's messages.
        modelBuilder.ConfigureOutbox(Schema);

        modelBuilder.Entity<SupplierProduct>(entity =>
        {
            entity.ToTable("supplier_products", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.SupplierTaxNumber).HasMaxLength(20).IsRequired();
            entity.Property(e => e.SupplierKey).HasMaxLength(SupplierProduct.MaxKeyLength).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.SupplierTaxNumber, e.SupplierKey }).IsUnique();
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.CustomerName).HasMaxLength(250);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.ReturnInvoiceNumber).HasMaxLength(50);
            entity.Property(e => e.PaymentIban).HasMaxLength(34);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasColumnType("numeric(18,6)");
            entity.Property(e => e.InvoiceDiscountRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.PaymentMeansCode).HasMaxLength(4);
            entity.Property(e => e.PaymentNote).HasMaxLength(500);
            entity.Property(e => e.OrderNumber).HasMaxLength(50);
            entity.Property(e => e.IncotermsCode).HasMaxLength(3);
            entity.Property(e => e.TransportModeCode).HasMaxLength(2);
            foreach (var amount in new[] { nameof(Invoice.SubTotal), nameof(Invoice.DiscountTotal), nameof(Invoice.VatTotal),
                         nameof(Invoice.WithholdingTotal), nameof(Invoice.Total), nameof(Invoice.PayableTotal),
                         nameof(Invoice.InvoiceDiscountAmount), nameof(Invoice.RoundingAmount) })
            {
                entity.Property(amount).HasColumnType("numeric(18,2)");
            }

            // Kept with the invoice as one JSON array; they are only ever read and written with it.
            entity.OwnsMany(e => e.DespatchReferences, reference =>
            {
                reference.ToJson("DespatchReferences");
                reference.Property(r => r.Number).HasMaxLength(50);
            });

            ConfigureParty(entity.OwnsOne(e => e.Party));
            entity.Navigation(e => e.Party).IsRequired();

            // Unique per company, so an allocator bug can never print one number twice. Incoming numbers are the
            // sellers' own and two sellers may print the same one: they are unique per seller VKN, by an index the
            // IncomingNumberPerSeller migration writes in SQL, as EF cannot index the owned party's column here.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceType, e.DocumentNumber })
                .IsUnique()
                .HasFilter("\"DocumentNumber\" IS NOT NULL AND \"InvoiceType\" = 0");
            // Per company and direction: a sender and its buyer may both keep their books here.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceType, e.Ettn })
                .IsUnique()
                .HasFilter("\"Ettn\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.InvoiceDate });
            // Classification: the shared module's ids, without foreign keys across modules.
            entity.Property(e => e.TagIds).HasColumnType("uuid[]");
            entity.HasIndex(e => e.TagIds).HasMethod("gin");
            entity.HasIndex(e => e.CategoryId).HasFilter("\"CategoryId\" IS NOT NULL");
            entity.HasIndex(e => e.FolderId).HasFilter("\"FolderId\" IS NOT NULL");
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Despatch>(entity =>
        {
            entity.ToTable("despatches", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(50);
            entity.Property(e => e.CustomerName).HasMaxLength(250);
            entity.Property(e => e.Notes).HasMaxLength(2000);
            entity.Property(e => e.DeliveryCity).HasMaxLength(100);
            entity.Property(e => e.DeliveryDistrict).HasMaxLength(100);
            entity.Property(e => e.DeliveryAddressLine).HasMaxLength(500);
            entity.Property(e => e.DeliveryPostalCode).HasMaxLength(10);
            ConfigureParty(entity.OwnsOne(e => e.Party));
            entity.Navigation(e => e.Party).IsRequired();
            entity.OwnsOne(e => e.Transport, transport =>
            {
                transport.Property(t => t.CarrierTaxNumber).HasColumnName("CarrierTaxNumber").HasMaxLength(11);
                transport.Property(t => t.CarrierName).HasColumnName("CarrierName").HasMaxLength(250);
                transport.Property(t => t.DriverName).HasColumnName("DriverName").HasMaxLength(100);
                transport.Property(t => t.DriverSurname).HasColumnName("DriverSurname").HasMaxLength(100);
                transport.Property(t => t.DriverIdNumber).HasColumnName("DriverIdNumber").HasMaxLength(11);
                transport.Property(t => t.VehiclePlate).HasColumnName("VehiclePlate").HasMaxLength(20);
                transport.Property(t => t.TrailerPlate).HasColumnName("TrailerPlate").HasMaxLength(20);
                transport.Property(t => t.CarrierCity).HasColumnName("CarrierCity").HasMaxLength(100);
                transport.Property(t => t.CarrierDistrict).HasColumnName("CarrierDistrict").HasMaxLength(100);
            });
            entity.Navigation(e => e.Transport).IsRequired();

            // Unique per company, so an allocator bug can never print one number twice.
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DocumentNumber })
                .IsUnique()
                .HasFilter("\"DocumentNumber\" IS NOT NULL");
            entity.HasIndex(e => e.Ettn).IsUnique().HasFilter("\"Ettn\" IS NOT NULL");
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.DespatchDate });
            // The despatches billed on an invoice are found by it when that invoice is cancelled.
            entity.HasIndex(e => e.InvoiceId).HasFilter("\"InvoiceId\" IS NOT NULL");
            // Classification: the shared module's ids, without foreign keys across modules.
            entity.Property(e => e.TagIds).HasColumnType("uuid[]");
            entity.HasIndex(e => e.TagIds).HasMethod("gin");
            entity.HasIndex(e => e.CategoryId).HasFilter("\"CategoryId\" IS NOT NULL");
            entity.HasIndex(e => e.FolderId).HasFilter("\"FolderId\" IS NOT NULL");
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.DespatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DespatchLine>(entity =>
        {
            entity.ToTable("despatch_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.DespatchId, e.LineNumber }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.Id });
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(100);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Quantity).HasColumnType("numeric(18,4)");
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,4)");
            entity.Ignore(e => e.Amount);
        });

        modelBuilder.Entity<Driver>(entity =>
        {
            entity.ToTable("drivers", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.LastName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.IdNumber).HasMaxLength(11).IsRequired();
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.IdNumber }).IsUnique();
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("vehicles", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.PlateNumber).HasMaxLength(20).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.CompanyId, e.PlateNumber }).IsUnique();
        });

        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.ToTable("invoice_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.InvoiceId, e.LineNumber }).IsUnique();
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(100);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.UnitCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.VatExemptionCode).HasMaxLength(10);
            entity.Property(e => e.VatExemptionReason).HasMaxLength(250);
            entity.Property(e => e.WithholdingCode).HasMaxLength(10);
            entity.Property(e => e.Note).HasMaxLength(500);
            entity.Property(e => e.CustomsCode).HasMaxLength(12);
            entity.Property(e => e.Barcode).HasMaxLength(100);
            entity.Property(e => e.Quantity).HasColumnType("numeric(18,4)");
            entity.Property(e => e.UnitPrice).HasColumnType("numeric(18,4)");
            entity.Property(e => e.VatRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.DiscountRate).HasColumnType("numeric(5,2)");
            entity.Property(e => e.WithholdingRate).HasColumnType("numeric(5,2)");
            entity.Ignore(e => e.DiscountedAmount);
            entity.OwnsMany(e => e.Discounts, d => d.ToJson("Discounts"));
            foreach (var amount in new[] { nameof(InvoiceLine.GrossAmount), nameof(InvoiceLine.DiscountAmount), nameof(InvoiceLine.NetAmount),
                         nameof(InvoiceLine.VatAmount), nameof(InvoiceLine.WithholdingAmount), nameof(InvoiceLine.LineTotal),
                         nameof(InvoiceLine.InvoiceDiscountShare) })
            {
                entity.Property(amount).HasColumnType("numeric(18,2)");
            }
        });
    }

    private static void ConfigureParty<TOwner>(OwnedNavigationBuilder<TOwner, InvoiceParty> party) where TOwner : class
    {
        party.Property(p => p.TaxNumber).HasColumnName("PartyTaxNumber").HasMaxLength(20);
        party.Property(p => p.Name).HasColumnName("PartyName").HasMaxLength(250);
        party.Property(p => p.TaxOffice).HasColumnName("PartyTaxOffice").HasMaxLength(100);
        party.Property(p => p.Country).HasColumnName("PartyCountry").HasMaxLength(100);
        party.Property(p => p.City).HasColumnName("PartyCity").HasMaxLength(100);
        party.Property(p => p.District).HasColumnName("PartyDistrict").HasMaxLength(100);
        party.Property(p => p.AddressLine).HasColumnName("PartyAddressLine").HasMaxLength(500);
        party.Property(p => p.Email).HasColumnName("PartyEmail").HasMaxLength(150);
        party.Property(p => p.Phone).HasColumnName("PartyPhone").HasMaxLength(50);
        party.Property(p => p.PkAlias).HasColumnName("PartyPkAlias").HasMaxLength(150);
    }
}
