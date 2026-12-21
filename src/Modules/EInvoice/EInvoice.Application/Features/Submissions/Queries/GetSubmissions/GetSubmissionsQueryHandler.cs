using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Features.Submissions.Queries.GetSubmissions;

public class GetSubmissionsQueryHandler : IQueryHandler<GetSubmissionsQuery, IReadOnlyList<SubmissionDto>>
{
    private readonly IEInvoiceDbContext _db;

    public GetSubmissionsQueryHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<IReadOnlyList<SubmissionDto>> Handle(GetSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var ids = request.DocumentIds.ToList();
        var submissions = await _db.Submissions.AsNoTracking().Where(s => ids.Contains(s.InvoiceId)).ToListAsync(cancellationToken);
        return submissions.Select(SubmissionDto.From).ToList();
    }
}
