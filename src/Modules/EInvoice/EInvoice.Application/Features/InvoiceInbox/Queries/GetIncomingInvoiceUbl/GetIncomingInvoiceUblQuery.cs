using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoiceUbl;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record GetIncomingInvoiceUblQuery(Guid Id) : IQuery<DocumentFile>;
