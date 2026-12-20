using BuildingBlocks.Application.Common.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TenantManagement.Infrastructure.Data;

namespace TenantManagement.Infrastructure.Services;

/// <summary>
/// TEMPORARY: Ensures MinIO folder markers exist for all pre-existing tenants and companies on startup.
/// Remove this class and its Program.cs call once all environments (dev/prod) have been backfilled.
/// </summary>
public sealed class MinioExistingTenantBackfill
{
    private readonly MasterDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<MinioExistingTenantBackfill> _logger;

    public MinioExistingTenantBackfill(
        MasterDbContext db,
        IFileStorageService storage,
        ILogger<MinioExistingTenantBackfill> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        var companies = await _db.Companies.AsNoTracking()
            .Select(c => new { c.TenantId, c.Id })
            .ToListAsync(cancellationToken);

        foreach (var company in companies)
        {
            await _storage.EnsureCompanyFoldersAsync(company.TenantId, company.Id, cancellationToken);
        }

        _logger.LogInformation(
            "MinIO startup backfill ensured folder structure for {CompanyCount} existing companies.",
            companies.Count);
    }
}
