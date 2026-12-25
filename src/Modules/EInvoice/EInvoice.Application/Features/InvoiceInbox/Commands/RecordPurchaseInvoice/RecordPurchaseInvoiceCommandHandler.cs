using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.RecordPurchaseInvoice;

public class RecordPurchaseInvoiceCommandHandler : ICommandHandler<RecordPurchaseInvoiceCommand, PurchaseRecordResult>
{
    private readonly InboxService _inbox;

    public RecordPurchaseInvoiceCommandHandler(InboxService inbox) => _inbox = inbox;

    public Task<PurchaseRecordResult> Handle(RecordPurchaseInvoiceCommand request, CancellationToken cancellationToken) =>
        _inbox.RecordPurchaseAsync(request.Id, request.CustomerId, request.Lines, request.WarehouseId, cancellationToken);
}
