using Approvals.Application.Abstractions;
using Approvals.Application.Features.Policies.Dtos;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Policies.Commands.UpdateApprovalPolicy;

public sealed class UpdateApprovalPolicyCommandHandler(IApprovalsDbContext db)
    : ICommandHandler<UpdateApprovalPolicyCommand, ApprovalPolicyDto>
{
    public async Task<ApprovalPolicyDto> Handle(
        UpdateApprovalPolicyCommand request,
        CancellationToken cancellationToken)
    {
        var policy = await db.ApprovalPolicies
            .Include(p => p.Steps)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalPolicy), request.Id);

        policy.Update(
            request.Name,
            request.DocumentType,
            request.MinAmount,
            request.MaxAmount,
            request.Currency,
            request.BranchId,
            request.IsActive,
            request.Priority,
            request.Steps.Select(s => new ApprovalPolicyStepSpec(s.Name, s.ApproverRoleName, s.ApproverUserId, s.RequireAll)),
            DateTime.UtcNow);

        await db.SaveChangesAsync(cancellationToken);

        return new ApprovalPolicyDto(
            policy.Id,
            policy.Name,
            policy.DocumentType,
            policy.MinAmount,
            policy.MaxAmount,
            policy.Currency,
            policy.BranchId,
            policy.IsActive,
            policy.Priority,
            policy.CreatedAtUtc,
            policy.UpdatedAtUtc,
            policy.Steps
                .OrderBy(s => s.StepOrder)
                .Select(s => new ApprovalPolicyStepDto(
                    s.Id,
                    s.StepOrder,
                    s.Name,
                    s.ApproverRoleName,
                    s.ApproverUserId,
                    s.RequireAll))
                .ToList());
    }
}
