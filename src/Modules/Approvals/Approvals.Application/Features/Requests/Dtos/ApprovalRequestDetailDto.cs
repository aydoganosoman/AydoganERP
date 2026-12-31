using Approvals.Contracts.Enums;
using Approvals.Domain.Enums;

namespace Approvals.Application.Features.Requests.Dtos;

public sealed record ApprovalRequestDetailDto(
    Guid Id,
    Guid BranchId,
    Guid? PolicyId,
    ApprovalDocumentType DocumentType,
    Guid DocumentId,
    string DocumentNumber,
    string DocumentSummary,
    decimal Amount,
    string Currency,
    Guid RequestedByUserId,
    DateTime RequestedAtUtc,
    ApprovalRequestStatus Status,
    int CurrentStepOrder,
    int TotalSteps,
    DateTime? CompletedAtUtc,
    Guid? CompletedByUserId,
    string? RejectionReason,
    IReadOnlyList<ApprovalDecisionDto> Decisions);
