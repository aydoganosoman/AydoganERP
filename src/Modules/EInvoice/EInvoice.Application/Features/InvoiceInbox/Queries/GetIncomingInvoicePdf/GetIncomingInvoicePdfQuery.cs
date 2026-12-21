using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoicePdf;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record GetIncomingInvoicePdfQuery(Guid Id) : IQuery<DocumentFile>;
