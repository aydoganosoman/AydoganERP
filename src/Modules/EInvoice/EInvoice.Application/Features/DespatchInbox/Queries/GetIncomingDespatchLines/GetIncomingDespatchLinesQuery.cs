using BuildingBlocks.Application.Messaging;
using EInvoice.Ubl;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchLines;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record GetIncomingDespatchLinesQuery(Guid Id) : IQuery<IReadOnlyList<ReceivedDespatchLine>>;
