using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.Submissions.Commands.RetrySubmission;

public class RetrySubmissionCommandHandler : ICommandHandler<RetrySubmissionCommand, SubmissionDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public RetrySubmissionCommandHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<SubmissionDto> Handle(RetrySubmissionCommand request, CancellationToken cancellationToken)
    {
        var submission = await _db.Submissions.FirstOrDefaultAsync(s => s.InvoiceId == request.InvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(EInvoiceSubmission), request.InvoiceId);

        submission.Retry(_time.GetUtcNow().UtcDateTime);
        await _db.SaveChangesAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }
}
