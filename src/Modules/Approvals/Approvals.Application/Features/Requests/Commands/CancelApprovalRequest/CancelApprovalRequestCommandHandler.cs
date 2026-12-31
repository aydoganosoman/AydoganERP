using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Requests.Commands.CancelApprovalRequest;

public sealed class CancelApprovalRequestCommandHandler(
    IApprovalsDbContext db,
    ICurrentUserService currentUser) : ICommandHandler<CancelApprovalRequestCommand, ApprovalRequestDetailDto>
{
    public async Task<ApprovalRequestDetailDto> Handle(
        CancelApprovalRequestCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var item = await db.ApprovalRequests
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalRequest), request.Id);

        item.Cancel(actorUserId, request.Reason, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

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
