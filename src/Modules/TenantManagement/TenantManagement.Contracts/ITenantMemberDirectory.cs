using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TenantManagement.Contracts;

public record TenantMemberRole(string RoleName, Guid? CompanyId);

public record PendingInvitation(Guid Id, string Email, DateTime ExpiresAt, IReadOnlyList<string> RoleNames);

public record TenantMember(Guid UserId, string Email, string Status, IReadOnlyList<TenantMemberRole> Roles);

/// <summary>Who belongs to a tenant. Identity owns the memberships; tenant administration only reads them.</summary>
public interface ITenantMemberDirectory
{
    /// <summary>Member counts per tenant; a tenant without members is absent from the result.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountMembersAsync(IReadOnlyCollection<Guid> tenantIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TenantMember>> GetMembersAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Invitations that can still be accepted.</summary>
    Task<IReadOnlyList<PendingInvitation>> GetPendingInvitationsAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
