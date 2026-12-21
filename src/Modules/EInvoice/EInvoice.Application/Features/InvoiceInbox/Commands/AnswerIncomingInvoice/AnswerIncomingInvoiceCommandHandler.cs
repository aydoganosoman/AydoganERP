using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Application.Features.InvoiceInbox.Services;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.AnswerIncomingInvoice;

public class AnswerIncomingInvoiceCommandHandler : ICommandHandler<AnswerIncomingInvoiceCommand, IncomingInvoiceDto>
{
    private readonly InboxService _inbox;

    public AnswerIncomingInvoiceCommandHandler(InboxService inbox) => _inbox = inbox;

    public Task<IncomingInvoiceDto> Handle(AnswerIncomingInvoiceCommand request, CancellationToken cancellationToken) =>
        _inbox.AnswerAsync(request.Id, request.Answer, request.Reason, cancellationToken);
}
