using System;
using System.Threading;
using System.Threading.Tasks;

namespace TenantManagement.Contracts;

/// <summary>
/// How a tenant's administrator was set up. An existing account joins at once; a new address gets an
/// invitation whose token is returned here only, because the platform sends no e-mail itself.
/// </summary>
public record TenantAdminGrant(string Email, bool AddedExistingUser, string? InvitationToken, DateTime? InvitationExpiresAt);

public record OnboardedTenant(Guid TenantId, TenantAdminGrant Admin);

/// <summary>Opens tenants with their first administrator. Identity implements it; it owns users and roles.</summary>
public interface ITenantAdminOnboarding
{
    /// <summary>Creates the tenant and its TenantAdmin together. Returns null if the domain is taken.</summary>
    Task<OnboardedTenant?> CreateTenantAsync(NewTenant tenant, string adminEmail, Guid invitedByUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Makes the address a TenantAdmin of an existing tenant; a new invitation replaces an open one.</summary>
    Task<TenantAdminGrant> GrantAdminAsync(Guid tenantId, string adminEmail, Guid invitedByUserId,
        CancellationToken cancellationToken = default);
}
