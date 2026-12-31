using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using Approvals.Contracts.Events;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Requests.Commands.ApproveRequest;

public sealed class ApproveRequestCommandHandler(
    IApprovalsDbContext db,
    ICurrentUserService currentUser) : ICommandHandler<ApproveRequestCommand, ApprovalRequestDetailDto>
{
    public async Task<ApprovalRequestDetailDto> Handle(
        ApproveRequestCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var item = await db.ApprovalRequests
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalRequest), request.Id);

        var nowUtc = DateTime.UtcNow;
        var completed = item.ApproveStep(actorUserId, request.Comment, nowUtc);

        if (completed)
        {
            db.AddOutboxEvent(new ApprovalCompletedIntegrationEvent(
                item.TenantId,
                item.CompanyId,
                item.BranchId,
                item.Id,
                item.DocumentType,
                item.DocumentId,
                IsApproved: true,
                DecidedByUserId: actorUserId,
                Reason: string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
                CompletedAtUtc: nowUtc));
        }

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
