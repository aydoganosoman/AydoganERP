using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.SyncInbox;

public class SyncInboxCommandHandler : ICommandHandler<SyncInboxCommand, InboxSyncResult>
{
    private readonly InboxService _inbox;

    public SyncInboxCommandHandler(InboxService inbox) => _inbox = inbox;

    public Task<InboxSyncResult> Handle(SyncInboxCommand request, CancellationToken cancellationToken) =>
        _inbox.SyncAsync(force: true, cancellationToken);
}
