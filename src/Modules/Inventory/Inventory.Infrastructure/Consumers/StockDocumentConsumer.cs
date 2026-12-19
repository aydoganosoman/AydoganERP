using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Contracts.Events;
using Inventory.Application.StockDocuments;
using Inventory.Domain.Entities;
using MassTransit;

namespace Inventory.Infrastructure.Consumers;

/// <summary>
/// What Finance's documents mean for stock is decided here: a sale takes goods out, a purchase brings them in, and a return
/// does the opposite. Messages can arrive more than once and out of order; the commands allow for both.
/// </summary>
public class StockDocumentConsumer(ITenantContext tenant, ISender sender)
    : IConsumer<InvoiceIssuedIntegrationEvent>, IConsumer<InvoiceCancelledIntegrationEvent>, IConsumer<DespatchIssuedIntegrationEvent>
{
    public Task Consume(ConsumeContext<InvoiceIssuedIntegrationEvent> context)
    {
        var m = context.Message;
        var type = (m.Incoming, m.IsReturn) switch
        {
            (false, false) => StockMovementType.Sale,
            (false, true) => StockMovementType.ReturnFromCustomer,
            (true, false) => StockMovementType.Purchase,
            (true, true) => StockMovementType.ReturnToSupplier
        };

        Enter(m.TenantId, m.CompanyId);
        return sender.Send(new ApplyStockDocumentCommand(StockMovement.SourceInvoice, m.InvoiceId, m.DocumentNumber, type, m.OccurredAt,
            Lines(m.Lines), m.CoveredByDespatches), context.CancellationToken);
    }

    public Task Consume(ConsumeContext<InvoiceCancelledIntegrationEvent> context)
    {
        var m = context.Message;
        Enter(m.TenantId, m.CompanyId);
        return sender.Send(new CancelStockDocumentCommand(StockMovement.SourceInvoice, m.InvoiceId, m.DocumentNumber, m.CancelledAt),
            context.CancellationToken);
    }

    public Task Consume(ConsumeContext<DespatchIssuedIntegrationEvent> context)
    {
        var m = context.Message;
        Enter(m.TenantId, m.CompanyId);
        return sender.Send(new ApplyStockDocumentCommand(StockMovement.SourceDespatch, m.DespatchId, m.DocumentNumber,
            StockMovementType.Sale, m.DespatchedAt, Lines(m.Lines)), context.CancellationToken);
    }

    // There is no request here: the message says whose data this is, and row-level security works from that.
    private void Enter(Guid tenantId, Guid companyId)
    {
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);
    }

    private static List<StockDocumentLine> Lines(IEnumerable<DocumentProductLine> lines) =>
        lines.Select(l => new StockDocumentLine(l.ProductId, l.UnitCode, l.Quantity)).ToList();
}
