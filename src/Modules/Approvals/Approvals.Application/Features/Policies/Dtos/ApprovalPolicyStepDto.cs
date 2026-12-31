namespace Approvals.Application.Features.Policies.Dtos;

public sealed record ApprovalPolicyStepDto(
    Guid Id,
    int StepOrder,
    string Name,
    string? ApproverRoleName,
    Guid? ApproverUserId,
    bool RequireAll);
