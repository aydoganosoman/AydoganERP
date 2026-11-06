using System;

namespace Identity.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public bool IsGlobalSuperAdmin { get; private set; }
    public DateTime CreatedAt { get; private set; }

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
}
