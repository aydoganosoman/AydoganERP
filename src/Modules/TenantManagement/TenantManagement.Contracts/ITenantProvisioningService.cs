using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace TenantManagement.Contracts;

public record NewTenant(string Name, string Subdomain, string? CustomDomain, string Plan, Guid? OwnerUserId);

/// <summary>The only way for other modules to create a tenant.</summary>
public interface ITenantProvisioningService
{
    Task<bool> IsSubdomainAvailableAsync(string subdomain, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the tenant and its event atomically. Returns null if the domain is taken.
    /// A caller on the same database can pass its open transaction to commit both modules' writes
    /// together; on a null result that transaction is no longer usable and must be rolled back.
    /// </summary>
    Task<Guid?> CreateTenantAsync(NewTenant tenant, DbTransaction? sharedTransaction = null,
        CancellationToken cancellationToken = default);
}
