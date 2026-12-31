using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Requests.Queries.ListApprovalRequests;

public sealed class ListApprovalRequestsQueryHandler(IApprovalsDbContext db)
    : IQueryHandler<ListApprovalRequestsQuery, IReadOnlyList<ApprovalRequestDto>>
{
    public async Task<IReadOnlyList<ApprovalRequestDto>> Handle(
        ListApprovalRequestsQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.ApprovalRequests.AsNoTracking();

        if (request.Status.HasValue)
        {
            query = query.Where(r => r.Status == request.Status.Value);
        }

        if (request.DocumentType.HasValue)
        {
            query = query.Where(r => r.DocumentType == request.DocumentType.Value);
        }

        if (request.DocumentId.HasValue)
        {
            query = query.Where(r => r.DocumentId == request.DocumentId.Value);
        }

        return await query
            .OrderByDescending(r => r.RequestedAtUtc)
            .Select(r => new ApprovalRequestDto(
                r.Id,
                r.BranchId,
                r.PolicyId,
                r.DocumentType,
                r.DocumentId,
                r.DocumentNumber,
                r.DocumentSummary,
                r.Amount,
                r.Currency,
                r.RequestedByUserId,
                r.RequestedAtUtc,
                r.Status,
                r.CurrentStepOrder,
                r.TotalSteps,
                r.CompletedAtUtc,
                r.CompletedByUserId,
                r.RejectionReason))
            .ToListAsync(cancellationToken);
    }
}
