using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TenantManagement.Contracts;

/// <summary>Decrypted integrator credentials. Keep in memory only for the call; never log them.</summary>
public record EInvoiceCredentials(string ProviderKey, string Username, string Password, string? ConnectorGuid, bool IsTestMode)
{
    public override string ToString() => $"EInvoiceCredentials {{ ProviderKey = {ProviderKey}, Username = {Username} }}";
}

/// <summary>Server-side access to a company's e-invoice account, for the module that sends invoices.</summary>
public interface IEInvoiceCredentialStore
{
    /// <summary>Returns null when the company has no active settings.</summary>
    Task<EInvoiceCredentials?> GetActiveAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Every company with an active account, for background work; no credentials are read.</summary>
    Task<IReadOnlyList<(Guid TenantId, Guid CompanyId)>> ListActiveCompaniesAsync(CancellationToken cancellationToken = default);
}
