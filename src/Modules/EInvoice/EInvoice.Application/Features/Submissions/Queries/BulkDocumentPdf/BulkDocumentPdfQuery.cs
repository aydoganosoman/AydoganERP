using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.Submissions.Queries.BulkDocumentPdf;

/// <summary>
/// The PDFs of the given sent documents in one zip. A document that was not sent, or whose PDF the integrator
/// could not give, is listed in a text file inside the zip instead.
/// </summary>
public record BulkDocumentPdfQuery(IReadOnlyList<Guid> DocumentIds) : IQuery<DocumentFile>;
