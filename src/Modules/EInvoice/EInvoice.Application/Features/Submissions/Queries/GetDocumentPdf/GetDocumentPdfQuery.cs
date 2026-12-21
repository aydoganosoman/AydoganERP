using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.Submissions.Queries.GetDocumentPdf;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record GetDocumentPdfQuery(Guid InvoiceId) : IQuery<DocumentFile>;
