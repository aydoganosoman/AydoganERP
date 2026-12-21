using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Logo.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.Logo.Queries.DownloadCompanyLogo;

public sealed class DownloadCompanyLogoQueryHandler : IQueryHandler<DownloadCompanyLogoQuery, CompanyLogoDownload?>
{
    private readonly ICompanySettingsDbContext _db;
    private readonly IFileStorageService _storage;

    public DownloadCompanyLogoQueryHandler(ICompanySettingsDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<CompanyLogoDownload?> Handle(DownloadCompanyLogoQuery request, CancellationToken cancellationToken)
    {
        var defaults = await _db.CompanyDefaults.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (defaults is null || string.IsNullOrWhiteSpace(defaults.LogoObjectKey))
        {
            return null;
        }

        var file = await _storage.DownloadAsync(defaults.LogoObjectKey, cancellationToken);
        return new CompanyLogoDownload(defaults.LogoFileName ?? "logo", file);
    }
}
