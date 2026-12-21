using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.Submissions.Queries.GetSubmission;

public class GetSubmissionQueryHandler : IQueryHandler<GetSubmissionQuery, SubmissionDto?>
{
    private readonly IEInvoiceDbContext _db;

    public GetSubmissionQueryHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<SubmissionDto?> Handle(GetSubmissionQuery request, CancellationToken cancellationToken)
    {
        var submission = await _db.Submissions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.InvoiceId == request.InvoiceId, cancellationToken);
        return submission is null ? null : SubmissionDto.From(submission);
    }
}
