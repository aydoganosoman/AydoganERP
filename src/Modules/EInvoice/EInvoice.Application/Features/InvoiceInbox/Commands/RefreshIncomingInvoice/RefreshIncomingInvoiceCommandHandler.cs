using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.RefreshIncomingInvoice;

public class RefreshIncomingInvoiceCommandHandler : ICommandHandler<RefreshIncomingInvoiceCommand, IncomingInvoiceDto>
{
    private readonly InboxService _inbox;

    public RefreshIncomingInvoiceCommandHandler(InboxService inbox) => _inbox = inbox;

    public Task<IncomingInvoiceDto> Handle(RefreshIncomingInvoiceCommand request, CancellationToken cancellationToken) =>
        _inbox.RefreshAsync(request.Id, cancellationToken);
}
