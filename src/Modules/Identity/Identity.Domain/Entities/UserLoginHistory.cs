using System;

namespace Identity.Domain.Entities;

public class UserLoginHistory
{
    public const int MaxEmailLength = 150;
    public const int MaxFailureReasonLength = 200;
    public const int MaxIpAddressLength = 64;
    public const int MaxDeviceNameLength = 200;
    public const int MaxUserAgentLength = 512;

    public Guid Id { get; private set; }
    public Guid? UserId { get; private set; }
    public string Email { get; private set; } = null!;
    public bool IsSuccess { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public string? IpAddress { get; private set; }
    public string? DeviceName { get; private set; }
    public string? UserAgent { get; private set; }
    public Guid? RefreshTokenId { get; private set; }

    // EF Core Constructor
    private UserLoginHistory() { }

    public static UserLoginHistory Succeeded(
        Guid userId,
        string email,
        DateTime occurredAtUtc,
        string? ipAddress,
        string? deviceName,
        string? userAgent,
        Guid? refreshTokenId = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Email = NormalizeEmail(email),
            IsSuccess = true,
            OccurredAt = occurredAtUtc,
            IpAddress = Truncate(ipAddress, MaxIpAddressLength),
            DeviceName = Truncate(deviceName, MaxDeviceNameLength),
            UserAgent = Truncate(userAgent, MaxUserAgentLength),
            RefreshTokenId = refreshTokenId
        };

    public static UserLoginHistory Failed(
        Guid? userId,
        string email,
        string failureReason,
        DateTime occurredAtUtc,
        string? ipAddress,
        string? deviceName,
        string? userAgent) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Email = NormalizeEmail(email),
            IsSuccess = false,
            FailureReason = Truncate(failureReason, MaxFailureReasonLength),
            OccurredAt = occurredAtUtc,
            IpAddress = Truncate(ipAddress, MaxIpAddressLength),
            DeviceName = Truncate(deviceName, MaxDeviceNameLength),
            UserAgent = Truncate(userAgent, MaxUserAgentLength)
        };

    private static string NormalizeEmail(string email) =>
        Truncate(email.ToLowerInvariant(), MaxEmailLength) ?? string.Empty;

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
