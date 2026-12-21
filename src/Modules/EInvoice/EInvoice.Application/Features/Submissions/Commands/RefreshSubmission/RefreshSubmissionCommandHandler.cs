using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Services;

namespace EInvoice.Application.Features.Submissions.Commands.RefreshSubmission;

public class RefreshSubmissionCommandHandler : ICommandHandler<RefreshSubmissionCommand, SubmissionDto>
{
    private readonly SubmissionProcessor _processor;

    public RefreshSubmissionCommandHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<SubmissionDto> Handle(RefreshSubmissionCommand request, CancellationToken cancellationToken) =>
        _processor.RefreshAsync(request.InvoiceId, cancellationToken);
}
