using Approvals.Contracts.Enums;

namespace Approvals.Contracts;

public interface IApprovalSubmissionService
{
    Task<ApprovalSubmissionResult> SubmitAsync(SubmitApprovalInput input, CancellationToken ct = default);
    Task CancelPendingAsync(ApprovalDocumentType documentType, Guid documentId, Guid actorUserId, string? reason = null, CancellationToken ct = default);
}
