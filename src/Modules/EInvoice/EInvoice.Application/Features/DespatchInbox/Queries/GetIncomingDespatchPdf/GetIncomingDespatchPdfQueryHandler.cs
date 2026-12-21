using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchPdf;

public class GetIncomingDespatchPdfQueryHandler : IQueryHandler<GetIncomingDespatchPdfQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingDespatchPdfQueryHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingDespatchPdfQuery request, CancellationToken cancellationToken) =>
        _inbox.GetDespatchPdfAsync(request.Id, cancellationToken);
}
