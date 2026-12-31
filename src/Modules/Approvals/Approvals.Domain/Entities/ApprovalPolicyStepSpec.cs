namespace Approvals.Domain.Entities;

public sealed record ApprovalPolicyStepSpec(
    string Name,
    string? ApproverRoleName = null,
    Guid? ApproverUserId = null,
    bool RequireAll = false);
