using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoiceUbl;

public class GetIncomingInvoiceUblQueryHandler : IQueryHandler<GetIncomingInvoiceUblQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingInvoiceUblQueryHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingInvoiceUblQuery request, CancellationToken cancellationToken) =>
        _inbox.GetUblAsync(request.Id, cancellationToken);
}
