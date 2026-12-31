using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using Approvals.Contracts.Events;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Requests.Commands.RejectRequest;

public sealed class RejectRequestCommandHandler(
    IApprovalsDbContext db,
    ICurrentUserService currentUser) : ICommandHandler<RejectRequestCommand, ApprovalRequestDetailDto>
{
    public async Task<ApprovalRequestDetailDto> Handle(
        RejectRequestCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId ?? throw new ForbiddenAccessException();

        var item = await db.ApprovalRequests
            .Include(r => r.Decisions)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalRequest), request.Id);

        var nowUtc = DateTime.UtcNow;
        item.Reject(actorUserId, request.Reason, nowUtc);

        db.AddOutboxEvent(new ApprovalCompletedIntegrationEvent(
            item.TenantId,
            item.CompanyId,
            item.BranchId,
            item.Id,
            item.DocumentType,
            item.DocumentId,
            IsApproved: false,
            DecidedByUserId: actorUserId,
            Reason: item.RejectionReason,
            CompletedAtUtc: nowUtc));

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
