using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchUbl;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record GetIncomingDespatchUblQuery(Guid Id) : IQuery<DocumentFile>;
