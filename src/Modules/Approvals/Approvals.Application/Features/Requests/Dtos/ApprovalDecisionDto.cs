using Approvals.Domain.Enums;

namespace Approvals.Application.Features.Requests.Dtos;

public sealed record ApprovalDecisionDto(
    Guid Id,
    int StepOrder,
    ApprovalActionType Action,
    Guid ActorUserId,
    string? Comment,
    DateTime CreatedAtUtc);
