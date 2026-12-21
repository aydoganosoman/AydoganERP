using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchPdf;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record GetIncomingDespatchPdfQuery(Guid Id) : IQuery<DocumentFile>;
