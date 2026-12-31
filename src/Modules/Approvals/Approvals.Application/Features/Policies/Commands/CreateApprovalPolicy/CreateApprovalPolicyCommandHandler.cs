using Approvals.Application.Abstractions;
using Approvals.Application.Features.Policies.Dtos;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;

namespace Approvals.Application.Features.Policies.Commands.CreateApprovalPolicy;

public sealed class CreateApprovalPolicyCommandHandler(
    IApprovalsDbContext db,
    ITenantContext tenantContext) : ICommandHandler<CreateApprovalPolicyCommand, ApprovalPolicyDto>
{
    public async Task<ApprovalPolicyDto> Handle(
        CreateApprovalPolicyCommand request,
        CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.TenantId ?? throw new ForbiddenAccessException();
        var companyId = tenantContext.CompanyId ?? throw new ForbiddenAccessException();

        var policy = ApprovalPolicy.Create(
            Guid.NewGuid(),
            tenantId,
            companyId,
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

        db.ApprovalPolicies.Add(policy);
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
