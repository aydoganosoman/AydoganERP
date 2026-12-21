using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.DespatchInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.DespatchInbox.Commands.SendReceiptAdvice;

public class SendReceiptAdviceCommandHandler : ICommandHandler<SendReceiptAdviceCommand, IncomingDespatchDto>
{
    private readonly InboxService _inbox;

    public SendReceiptAdviceCommandHandler(InboxService inbox) => _inbox = inbox;

    public Task<IncomingDespatchDto> Handle(SendReceiptAdviceCommand request, CancellationToken cancellationToken) =>
        _inbox.SendReceiptAdviceAsync(request.Id, request.DeliveredAt, request.Note, request.Lines ?? [], cancellationToken);
}
