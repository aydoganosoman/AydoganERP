namespace Identity.Application.Features.Auth.Dtos;

public record ActiveSessionDto(
    Guid SessionId,
    Guid FamilyId,
    DateTime CreatedAt,
    DateTime? LastUsedAt,
    DateTime ExpiresAt,
    string? CreatedByIp,
    string? LastUsedByIp,
    string? DeviceName,
    string? UserAgent);
