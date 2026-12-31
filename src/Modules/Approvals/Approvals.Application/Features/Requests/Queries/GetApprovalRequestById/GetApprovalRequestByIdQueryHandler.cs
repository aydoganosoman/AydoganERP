using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Requests.Queries.GetApprovalRequestById;

public sealed class GetApprovalRequestByIdQueryHandler(IApprovalsDbContext db)
    : IQueryHandler<GetApprovalRequestByIdQuery, ApprovalRequestDetailDto>
{
    public async Task<ApprovalRequestDetailDto> Handle(
        GetApprovalRequestByIdQuery request,
        CancellationToken cancellationToken)
    {
        var item = await db.ApprovalRequests
            .AsNoTracking()
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalRequest), request.Id);

        return new ApprovalRequestDetailDto(
            item.Id,
            item.BranchId,
            item.PolicyId,
            item.DocumentType,
            item.DocumentId,
            item.DocumentNumber,
            item.DocumentSummary,
            item.Amount,
            item.Currency,
            item.RequestedByUserId,
            item.RequestedAtUtc,
            item.Status,
            item.CurrentStepOrder,
            item.TotalSteps,
            item.CompletedAtUtc,
            item.CompletedByUserId,
            item.RejectionReason,
            item.Decisions
                .OrderBy(d => d.CreatedAtUtc)
                .ThenBy(d => d.StepOrder)
                .Select(d => new ApprovalDecisionDto(
                    d.Id,
                    d.StepOrder,
                    d.Action,
                    d.ActorUserId,
                    d.Comment,
                    d.CreatedAtUtc))
                .ToList());
    }
}
