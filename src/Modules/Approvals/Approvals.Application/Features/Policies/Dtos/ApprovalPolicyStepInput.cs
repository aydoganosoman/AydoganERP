namespace Approvals.Application.Features.Policies.Dtos;

public sealed record ApprovalPolicyStepInput(
    string Name,
    string? ApproverRoleName = null,
    Guid? ApproverUserId = null,
    bool RequireAll = false);
