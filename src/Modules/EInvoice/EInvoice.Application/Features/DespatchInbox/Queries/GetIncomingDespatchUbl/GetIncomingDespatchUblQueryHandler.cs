using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchUbl;

public class GetIncomingDespatchUblQueryHandler : IQueryHandler<GetIncomingDespatchUblQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingDespatchUblQueryHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingDespatchUblQuery request, CancellationToken cancellationToken) =>
        _inbox.GetDespatchUblAsync(request.Id, cancellationToken);
}
