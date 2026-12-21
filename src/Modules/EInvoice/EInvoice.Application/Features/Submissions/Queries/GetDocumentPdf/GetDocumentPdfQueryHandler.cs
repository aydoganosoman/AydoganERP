using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.Submissions.Services;

namespace EInvoice.Application.Features.Submissions.Queries.GetDocumentPdf;

public class GetDocumentPdfQueryHandler : IQueryHandler<GetDocumentPdfQuery, DocumentFile>
{
    private readonly SubmissionProcessor _processor;

    public GetDocumentPdfQueryHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<DocumentFile> Handle(GetDocumentPdfQuery request, CancellationToken cancellationToken) =>
        _processor.GetPdfAsync(request.InvoiceId, cancellationToken);
}
