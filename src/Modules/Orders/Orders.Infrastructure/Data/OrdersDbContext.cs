using System.Data.Common;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Orders.Application.Abstractions;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Data;

public class OrdersDbContext : TenantDbContext, IOrdersDbContext, IOutboxDbContext, IInboxDbContext
{
    public const string Schema = "orders";

    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteLine> QuoteLines => Set<QuoteLine>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<OrderDocumentLink> OrderDocumentLinks => Set<OrderDocumentLink>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public OrdersDbContext(DbContextOptions<OrdersDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    public void AddOutboxEvent(object integrationEvent) =>
        OutboxMessages.Add(OutboxMessage.Create(integrationEvent));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureOutbox(Schema);
        modelBuilder.ConfigureInbox(Schema);

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.ToTable("quotes", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(Quote.DocumentNumberMaxLength).IsRequired();
            entity.Property(e => e.Direction).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.RevisionNo).IsRequired().HasDefaultValue(1);
            entity.Property(e => e.QuoteDate).IsRequired();
            entity.Property(e => e.ProspectName).HasMaxLength(Quote.ProspectNameMaxLength);
            entity.Property(e => e.ProspectTaxNumber).HasMaxLength(Quote.ProspectTaxNumberMaxLength);
            entity.Property(e => e.ProspectPhone).HasMaxLength(Quote.ProspectPhoneMaxLength);
            entity.Property(e => e.ProspectEmail).HasMaxLength(Quote.ProspectEmailMaxLength);
            entity.Property(e => e.ProspectAddress).HasMaxLength(Quote.ProspectAddressMaxLength);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasPrecision(18, 6).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(Quote.NotesMaxLength);
            entity.Property(e => e.SubTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.DiscountTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.VatTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.GrandTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.RejectionReason).HasMaxLength(Quote.RejectionReasonMaxLength);
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.HasIndex(e => new { e.CompanyId, e.DocumentNumber }).IsUnique();
            entity.HasIndex(e => new { e.CompanyId, e.Direction, e.Status, e.QuoteDate });
            entity.HasIndex(e => new { e.CompanyId, e.CustomerId });
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.QuoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuoteLine>(entity =>
        {
            entity.ToTable("quote_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.QuoteId).IsRequired();
            entity.Property(e => e.LineNumber).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(QuoteLine.ProductCodeMaxLength);
            entity.Property(e => e.Description).HasMaxLength(QuoteLine.DescriptionMaxLength).IsRequired();
            entity.Property(e => e.UnitCode).HasMaxLength(QuoteLine.UnitCodeMaxLength).IsRequired();
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.UnitPrice).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.DiscountRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.VatRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.LineSubTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.LineDiscountAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.LineVatAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.LineTotal).HasPrecision(18, 2).IsRequired();
            entity.HasIndex(e => new { e.QuoteId, e.LineNumber }).IsUnique();
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentNumber).HasMaxLength(Order.DocumentNumberMaxLength).IsRequired();
            entity.Property(e => e.Direction).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.OrderDate).IsRequired();
            entity.Property(e => e.ProspectName).HasMaxLength(Order.ProspectNameMaxLength);
            entity.Property(e => e.ProspectTaxNumber).HasMaxLength(Order.ProspectTaxNumberMaxLength);
            entity.Property(e => e.ProspectPhone).HasMaxLength(Order.ProspectPhoneMaxLength);
            entity.Property(e => e.ProspectEmail).HasMaxLength(Order.ProspectEmailMaxLength);
            entity.Property(e => e.ProspectAddress).HasMaxLength(Order.ProspectAddressMaxLength);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.ExchangeRate).HasPrecision(18, 6).IsRequired();
            entity.Property(e => e.ReserveStockOnApproval).IsRequired();
            entity.Property(e => e.IsStockReserved).IsRequired();
            entity.Property(e => e.SourceChannel).IsRequired();
            entity.Property(e => e.ExternalOrderId).HasMaxLength(Order.ExternalOrderIdMaxLength);
            entity.Property(e => e.ExternalOrderNumber).HasMaxLength(Order.ExternalOrderNumberMaxLength);
            entity.Property(e => e.CargoCompany).HasMaxLength(Order.CargoCompanyMaxLength);
            entity.Property(e => e.CargoTrackingNumber).HasMaxLength(Order.CargoTrackingNumberMaxLength);
            entity.Property(e => e.ShippingAddress).HasMaxLength(Order.ShippingAddressMaxLength);
            entity.Property(e => e.Notes).HasMaxLength(Order.NotesMaxLength);
            entity.Property(e => e.SubTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.DiscountTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.VatTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.GrandTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.RejectionReason).HasMaxLength(Order.RejectionReasonMaxLength);
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.HasIndex(e => new { e.CompanyId, e.DocumentNumber }).IsUnique();
            entity.HasIndex(e => new { e.CompanyId, e.SourceChannel, e.ExternalOrderId })
                .IsUnique()
                .HasFilter("\"ExternalOrderId\" IS NOT NULL");
            entity.HasIndex(e => new { e.CompanyId, e.Direction, e.Status, e.OrderDate });
            entity.HasIndex(e => new { e.CompanyId, e.CustomerId });
            entity.HasMany(e => e.Lines)
                .WithOne()
                .HasForeignKey(l => l.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.ToTable("order_lines", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.OrderId).IsRequired();
            entity.Property(e => e.LineNumber).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(OrderLine.ProductCodeMaxLength);
            entity.Property(e => e.Description).HasMaxLength(OrderLine.DescriptionMaxLength).IsRequired();
            entity.Property(e => e.UnitCode).HasMaxLength(OrderLine.UnitCodeMaxLength).IsRequired();
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.UnitPrice).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.DiscountRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.VatRate).HasPrecision(5, 2).IsRequired();
            entity.Property(e => e.LineSubTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.LineDiscountAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.LineVatAmount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.LineTotal).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.DespatchedQuantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.InvoicedQuantity).HasPrecision(18, 4).IsRequired();
            entity.HasIndex(e => new { e.OrderId, e.LineNumber }).IsUnique();
        });

        modelBuilder.Entity<OrderDocumentLink>(entity =>
        {
            entity.ToTable("order_document_links", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.OrderId).IsRequired();
            entity.Property(e => e.OrderNumber).HasMaxLength(OrderDocumentLink.OrderNumberMaxLength).IsRequired();
            entity.Property(e => e.OrderDate).IsRequired();
            entity.Property(e => e.OrderLineId).IsRequired();
            entity.Property(e => e.TargetDocumentType).IsRequired();
            entity.Property(e => e.TargetDocumentId).IsRequired();
            entity.Property(e => e.TargetDocumentNumber).HasMaxLength(OrderDocumentLink.TargetDocumentNumberMaxLength);
            entity.Property(e => e.Quantity).HasPrecision(18, 4).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.HasIndex(e => new { e.CompanyId, e.TargetDocumentType, e.TargetDocumentId });
            entity.HasIndex(e => new { e.CompanyId, e.OrderId });
        });

        modelBuilder.ApplyOrdersDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
