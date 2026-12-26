using System;

namespace Identity.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public bool IsGlobalSuperAdmin { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public string? LastLoginIp { get; private set; }
    public string? LastLoginDevice { get; private set; }
    public string? LastLoginUserAgent { get; private set; }

    // EF Core Constructor
    private User() { }

    public User(Guid id, string email, string passwordHash, bool isGlobalSuperAdmin = false)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email cannot be empty.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new ArgumentException("Password hash cannot be empty.", nameof(passwordHash));

        Id = id;
        Email = email.ToLowerInvariant().Trim();
        PasswordHash = passwordHash;
        IsGlobalSuperAdmin = isGlobalSuperAdmin;
        CreatedAt = DateTime.UtcNow;
    }

    public void PromoteToSuperAdmin() => IsGlobalSuperAdmin = true;
    public void DemoteFromSuperAdmin() => IsGlobalSuperAdmin = false;
    public void UpdatePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash)) throw new ArgumentException("Password hash cannot be empty.", nameof(newPasswordHash));
        PasswordHash = newPasswordHash;
    }

    public void RecordLogin(DateTime loggedInAtUtc, string? ipAddress, string? deviceName, string? userAgent)
    {
        LastLoginAt = loggedInAtUtc;
        LastLoginIp = Truncate(ipAddress, 64);
        LastLoginDevice = Truncate(deviceName, 200);
        LastLoginUserAgent = Truncate(userAgent, 512);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
