using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.PreviewPurchaseInvoice;

public class PreviewPurchaseInvoiceQueryHandler : IQueryHandler<PreviewPurchaseInvoiceQuery, PurchasePreview>
{
    private readonly InboxService _inbox;

    public PreviewPurchaseInvoiceQueryHandler(InboxService inbox) => _inbox = inbox;

    public Task<PurchasePreview> Handle(PreviewPurchaseInvoiceQuery request, CancellationToken cancellationToken) =>
        _inbox.PreviewPurchaseAsync(request.Id, cancellationToken);
}
