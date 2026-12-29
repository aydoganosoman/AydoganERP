using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TenantManagement.Contracts;

public record CompanyInfo(Guid Id, string Name, bool IsDefault);

public sealed record TenantCompanyRef(Guid TenantId, Guid CompanyId);

/// <summary>A company's identity as it is printed on the documents it issues.</summary>
public record CompanyProfile(
    Guid Id,
    string Name,
    string? TaxNumber,
    string? TaxOffice,
    Guid? CityId,
    Guid? DistrictId,
    string? AddressLine,
    string? Email,
    string? Phone,
    string? Website,
    string? MersisNo,
    string? TradeRegisterNo);

/// <summary>Live license access decision for a tenant.</summary>
public record TenantLicenseAccess(
    bool IsAllowed,
    string EffectiveStatus,
    string? DenialCode,
    string? DenialMessage,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int? RemainingDays);

/// <summary>Read access for modules that need a tenant's structure before a tenant context exists.</summary>
public interface ITenantDirectory
{
    /// <summary>False for a suspended or expired tenant and for one that does not exist.</summary>
    Task<bool> IsTenantActiveAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Returns the live license access decision and remaining days for a tenant.</summary>
    Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>How many users the tenant may have; null means no limit.</summary>
    Task<int?> GetUserLimitAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>How many active companies the tenant may have; null means no limit.</summary>
    Task<int?> GetCompanyLimitAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Storage quota in MB; null means no limit.</summary>
    Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Monthly outgoing e-document limit; null means no limit.</summary>
    Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Returns the canonical keys of all features currently enabled for the tenant.</summary>
    Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Returns the tenant's active companies.</summary>
    Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Returns all active companies across all active tenants.</summary>
    Task<IReadOnlyList<TenantCompanyRef>> GetAllActiveCompaniesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TenantCompanyRef>>([]);

    /// <summary>Returns null when the tenant has no such company.</summary>
    Task<CompanyProfile?> GetCompanyProfileAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default);
}

/// <summary>Reads monthly e-document usage for a tenant (implemented by EInvoice.Infrastructure).</summary>
public interface ITenantEInvoiceUsageReader
{
    Task<int> GetCurrentMonthSubmissionCountAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
