using System;
using System.Security.Cryptography;
using System.Text;

namespace Identity.Domain.Entities;

public class RefreshToken
{
    public const int MaxTokenHashLength = 64;
    public const int MaxRevokedReasonLength = 200;
    public const int MaxIpAddressLength = 64;
    public const int MaxDeviceNameLength = 200;
    public const int MaxUserAgentLength = 512;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid FamilyId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }
    public string? CreatedByIp { get; private set; }
    public string? LastUsedByIp { get; private set; }
    public string? DeviceName { get; private set; }
    public string? UserAgent { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsActive => !IsRevoked && !IsExpired;

    // EF Core Constructor
    private RefreshToken() { }

    /// <summary>Creates a refresh token. The plain Base64Url token exists only in this return value.</summary>
    public static (RefreshToken Token, string PlainToken) Create(
        Guid userId,
        TimeSpan lifetime,
        string? ipAddress,
        string? deviceName,
        string? userAgent,
        Guid? familyId = null,
        DateTime? utcNow = null)
    {
        if (userId == Guid.Empty) throw new ArgumentException("UserId cannot be empty.", nameof(userId));
        if (lifetime <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(lifetime), "Lifetime must be positive.");

        var plainToken = GeneratePlainToken();
        var createdAt = utcNow ?? DateTime.UtcNow;
        var normalizedIp = Truncate(ipAddress, MaxIpAddressLength);

        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FamilyId = familyId ?? Guid.NewGuid(),
            TokenHash = HashToken(plainToken),
            CreatedAt = createdAt,
            ExpiresAt = createdAt.Add(lifetime),
            CreatedByIp = normalizedIp,
            LastUsedByIp = normalizedIp,
            DeviceName = Truncate(deviceName, MaxDeviceNameLength),
            UserAgent = Truncate(userAgent, MaxUserAgentLength)
        };

        return (entity, plainToken);
    }

    public static string GeneratePlainToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(48);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    // Preserve Base64Url case sensitivity; never uppercase before hashing.
    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));

    public void Rotate(Guid replacedByTokenId, string? usedByIp, DateTime? utcNow = null)
    {
        if (replacedByTokenId == Guid.Empty)
        {
            throw new ArgumentException("ReplacedByTokenId cannot be empty.", nameof(replacedByTokenId));
        }

        var now = utcNow ?? DateTime.UtcNow;
        LastUsedAt = now;
        LastUsedByIp = Truncate(usedByIp, MaxIpAddressLength) ?? LastUsedByIp;
        RevokedAt = now;
        RevokedReason = "Rotated";
        ReplacedByTokenId = replacedByTokenId;
    }

    public void Revoke(string reason, string? revokedByIp = null, DateTime? utcNow = null)
    {
        if (IsRevoked) return;

        var now = utcNow ?? DateTime.UtcNow;
        RevokedAt = now;
        RevokedReason = Truncate(reason, MaxRevokedReasonLength) ?? "Revoked";

        var normalizedIp = Truncate(revokedByIp, MaxIpAddressLength);
        if (normalizedIp is not null)
        {
            LastUsedByIp = normalizedIp;
        }
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
