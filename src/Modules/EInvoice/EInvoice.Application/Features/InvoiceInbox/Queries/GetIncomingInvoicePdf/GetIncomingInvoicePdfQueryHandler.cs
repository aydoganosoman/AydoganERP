using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoicePdf;

public class GetIncomingInvoicePdfQueryHandler : IQueryHandler<GetIncomingInvoicePdfQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingInvoicePdfQueryHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingInvoicePdfQuery request, CancellationToken cancellationToken) =>
        _inbox.GetPdfAsync(request.Id, cancellationToken);
}
