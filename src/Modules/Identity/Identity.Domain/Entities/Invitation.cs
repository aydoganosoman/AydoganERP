using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Identity.Domain.Entities;

public class InvitationAssignment
{
    public Guid RoleId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public Guid? BranchId { get; private set; }

    private InvitationAssignment() { }

    public InvitationAssignment(Guid roleId, Guid? companyId, Guid? branchId = null)
    {
        RoleId = roleId;
        CompanyId = companyId;
        BranchId = branchId;
    }
}

public class Invitation
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Email { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public Guid InvitedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public List<InvitationAssignment> Assignments { get; private set; } = new();

    // EF Core Constructor
    private Invitation() { }

    /// <summary>Creates an invitation. The plain token exists only in this return value.</summary>
    public static (Invitation Invitation, string Token) Create(Guid tenantId, string email, Guid invitedByUserId,
        IEnumerable<InvitationAssignment> assignments)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var now = DateTime.UtcNow;

        var invitation = new Invitation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = NormalizeEmail(email),
            TokenHash = HashToken(token),
            InvitedByUserId = invitedByUserId,
            CreatedAt = now,
            ExpiresAt = now.Add(Lifetime),
            Assignments = new List<InvitationAssignment>(assignments)
        };

        return (invitation, token);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim().ToUpperInvariant())));

    public bool IsUsable => AcceptedAt == null && RevokedAt == null && ExpiresAt > DateTime.UtcNow;

    public void Accept() => AcceptedAt = DateTime.UtcNow;

    public void Revoke() => RevokedAt = DateTime.UtcNow;
}
