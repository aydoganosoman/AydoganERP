using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Services;
using EInvoice.Ubl;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatchLines;

public class GetIncomingDespatchLinesQueryHandler : IQueryHandler<GetIncomingDespatchLinesQuery, IReadOnlyList<ReceivedDespatchLine>>
{
    private readonly InboxService _inbox;

    public GetIncomingDespatchLinesQueryHandler(InboxService inbox) => _inbox = inbox;

    public Task<IReadOnlyList<ReceivedDespatchLine>> Handle(GetIncomingDespatchLinesQuery request, CancellationToken cancellationToken) =>
        _inbox.GetDespatchLinesAsync(request.Id, cancellationToken);
}
