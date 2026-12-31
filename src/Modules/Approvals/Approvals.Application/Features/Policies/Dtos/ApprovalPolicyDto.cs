using Approvals.Contracts.Enums;

namespace Approvals.Application.Features.Policies.Dtos;

public sealed record ApprovalPolicyDto(
    Guid Id,
    string Name,
    ApprovalDocumentType DocumentType,
    decimal? MinAmount,
    decimal? MaxAmount,
    string? Currency,
    Guid? BranchId,
    bool IsActive,
    int Priority,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<ApprovalPolicyStepDto> Steps);
