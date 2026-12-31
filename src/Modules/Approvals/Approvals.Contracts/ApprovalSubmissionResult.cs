namespace Approvals.Contracts;

public sealed record ApprovalSubmissionResult(
    Guid RequestId,
    Guid? PolicyId,
    int TotalSteps);
