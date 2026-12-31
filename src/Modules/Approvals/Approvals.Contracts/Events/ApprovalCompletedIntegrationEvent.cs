using Approvals.Contracts.Enums;

namespace Approvals.Contracts.Events;

public sealed record ApprovalCompletedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid BranchId,
    Guid RequestId,
    ApprovalDocumentType DocumentType,
    Guid DocumentId,
    bool IsApproved,
    Guid DecidedByUserId,
    string? Reason,
    DateTime CompletedAtUtc);
