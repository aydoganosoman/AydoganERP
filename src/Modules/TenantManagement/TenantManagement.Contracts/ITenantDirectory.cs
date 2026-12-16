using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TenantManagement.Contracts;

public record CompanyInfo(Guid Id, string Name, bool IsDefault);

/// <summary>Read access for modules that need a tenant's structure before a tenant context exists.</summary>
public interface ITenantDirectory
{
    /// <summary>Returns the tenant's active companies.</summary>
    Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
