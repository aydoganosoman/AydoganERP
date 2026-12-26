using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using Finance.Contracts.Events;
using Inventory.Application.Features.StockDocuments.Commands.ApplyStockDocument;
using Inventory.Application.Features.StockDocuments.Commands.CancelStockDocument;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;
using MassTransit;
using Inventory.Domain.Enums;

namespace Inventory.Infrastructure.Consumers;

/// <summary>
/// What Finance's documents mean for stock is decided here: a sale takes goods out, a purchase brings them in, and a return
/// does the opposite. Messages can arrive more than once and out of order; both the inbox and the commands allow for that.
/// </summary>
public class StockDocumentConsumer(ITenantContext tenant, ISender sender, InventoryDbContext db)
    : IConsumer<InvoiceIssuedIntegrationEvent>,
      IConsumer<InvoiceCancelledIntegrationEvent>,
      IConsumer<DespatchIssuedIntegrationEvent>,
      IConsumer<CommercialReceiptPostedIntegrationEvent>,
      IConsumer<CommercialReceiptCancelledIntegrationEvent>
{
    public Task Consume(ConsumeContext<InvoiceIssuedIntegrationEvent> context)
    {
        var m = context.Message;
        // In Turkish e-Fatura, an outgoing IADE is issued by us to return goods to a supplier (Alıştan İade -> stock out),
        // and an incoming IADE is received from a customer returning goods to us (Satıştan İade -> stock in).
        var type = (m.Incoming, m.IsReturn) switch
        {
            (false, false) => StockMovementType.Sale,
            (false, true) => StockMovementType.ReturnToSupplier,
            (true, false) => StockMovementType.Purchase,
            (true, true) => StockMovementType.ReturnFromCustomer
        };

        Enter(m.TenantId, m.CompanyId, m.BranchId);
        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(StockDocumentConsumer),
            ct => sender.Send(new ApplyStockDocumentCommand(StockMovement.SourceInvoice, m.InvoiceId, m.DocumentNumber, type, m.OccurredAt,
                Lines(m.Lines), m.CoveredByDespatches, m.WarehouseId), ct),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<InvoiceCancelledIntegrationEvent> context)
    {
        var m = context.Message;
        Enter(m.TenantId, m.CompanyId, m.BranchId);
        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(StockDocumentConsumer),
            ct => sender.Send(new CancelStockDocumentCommand(StockMovement.SourceInvoice, m.InvoiceId, m.DocumentNumber, m.CancelledAt), ct),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<DespatchIssuedIntegrationEvent> context)
    {
        var m = context.Message;
        Enter(m.TenantId, m.CompanyId, m.BranchId);
        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(StockDocumentConsumer),
            ct => sender.Send(new ApplyStockDocumentCommand(StockMovement.SourceDespatch, m.DespatchId, m.DocumentNumber,
                StockMovementType.Sale, m.DespatchedAt, Lines(m.Lines), DefaultWarehouseId: m.WarehouseId), ct),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<CommercialReceiptPostedIntegrationEvent> context)
    {
        var m = context.Message;
        var type = (m.IsPurchase, m.IsReturn) switch
        {
            (false, false) => StockMovementType.Sale,
            (true, false) => StockMovementType.Purchase,
            (false, true) => StockMovementType.ReturnFromCustomer,
            (true, true) => StockMovementType.ReturnToSupplier
        };

        Enter(m.TenantId, m.CompanyId, m.BranchId);
        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(StockDocumentConsumer),
            ct => sender.Send(new ApplyStockDocumentCommand(
                StockMovement.SourceCommercialReceipt,
                m.ReceiptId,
                m.ReceiptNumber,
                type,
                m.OccurredAt,
                Lines(m.Lines),
                DefaultWarehouseId: m.WarehouseId), ct),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<CommercialReceiptCancelledIntegrationEvent> context)
    {
        var m = context.Message;
        Enter(m.TenantId, m.CompanyId, m.BranchId);
        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(StockDocumentConsumer),
            ct => sender.Send(new CancelStockDocumentCommand(
                StockMovement.SourceCommercialReceipt,
                m.ReceiptId,
                m.ReceiptNumber,
                m.CancelledAt), ct),
            context.CancellationToken);
    }

    // There is no request here: the message says whose data this is, and row-level security works from that.
    private void Enter(Guid tenantId, Guid companyId, Guid branchId)
    {
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);
        if (branchId != Guid.Empty)
        {
            tenant.SetBranch(branchId);
        }
        else
        {
            tenant.SetAllBranchesScope();
        }
    }

    private static List<StockDocumentLine> Lines(IEnumerable<DocumentProductLine> lines) =>
        lines.Select(l => new StockDocumentLine(l.ProductId, l.UnitCode, l.Quantity, l.WarehouseId)).ToList();
}
