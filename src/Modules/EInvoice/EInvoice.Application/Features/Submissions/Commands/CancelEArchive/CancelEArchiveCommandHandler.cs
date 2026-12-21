using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Services;

namespace EInvoice.Application.Features.Submissions.Commands.CancelEArchive;

public class CancelEArchiveCommandHandler : ICommandHandler<CancelEArchiveCommand, SubmissionDto>
{
    private readonly SubmissionProcessor _processor;

    public CancelEArchiveCommandHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<SubmissionDto> Handle(CancelEArchiveCommand request, CancellationToken cancellationToken) =>
        _processor.CancelEArchiveAsync(request.InvoiceId, request.Reason, cancellationToken);
}
