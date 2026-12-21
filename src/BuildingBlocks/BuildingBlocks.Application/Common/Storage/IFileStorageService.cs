namespace BuildingBlocks.Application.Common.Storage;

/// <summary>
/// Multi-tenant object storage abstraction. All keys are scoped to the active tenant (and company,
/// when the target <see cref="StorageArea"/> is company-scoped).
/// </summary>
public interface IFileStorageService
{
    Task<StoredFileResult> UploadAsync(FileUploadRequest request, CancellationToken cancellationToken = default);

    Task<FileDownloadResult?> DownloadAsync(string objectKey, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(string objectKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Enqueues an asynchronous deletion retry for the given object key (used when direct deletion fails after DB commit).
    /// </summary>
    Task ScheduleDeleteAsync(string objectKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Idempotently creates the folder marker objects for a tenant and company.
    /// </summary>
    Task EnsureCompanyFoldersAsync(Guid tenantId, Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the total size in bytes of all objects stored under the given tenant prefix.
    /// </summary>
    Task<long> GetTenantUsageBytesAsync(Guid tenantId, CancellationToken cancellationToken = default);
}

/// <summary>Supplies the configured storage quota (in MB) for a tenant so uploads can enforce it.</summary>
public interface ITenantStorageQuotaProvider
{
    /// <summary>Storage quota in MB; null means unlimited.</summary>
    Task<int?> GetStorageQuotaMbAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
