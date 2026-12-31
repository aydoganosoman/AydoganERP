using Approvals.Contracts.Enums;

namespace Approvals.Contracts;

public sealed record SubmitApprovalInput(
    ApprovalDocumentType DocumentType,
    Guid DocumentId,
    string DocumentNumber,
    string DocumentSummary,
    decimal Amount,
    string Currency,
    Guid RequestedByUserId,
    Guid? BranchId = null);
