namespace Identity.Application.Features.Auth.Dtos;

public record LoginHistoryDto(
    Guid Id,
    Guid? UserId,
    string Email,
    bool IsSuccess,
    string? FailureReason,
    DateTime OccurredAt,
    string? IpAddress,
    string? DeviceName,
    string? UserAgent);
