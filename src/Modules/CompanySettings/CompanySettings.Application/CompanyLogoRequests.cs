using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CompanySettings.Application;

public sealed record CompanyLogoDto(bool HasLogo, string? FileName, string? ContentType);

public sealed record CompanyLogoDownload(string FileName, FileDownloadResult? File);

public sealed record GetCompanyLogoMetaQuery : IRequest<CompanyLogoDto>, ICompanySettingsRequest;

public sealed class GetCompanyLogoMetaHandler : IRequestHandler<GetCompanyLogoMetaQuery, CompanyLogoDto>
{
    private readonly ICompanySettingsDbContext _db;

    public GetCompanyLogoMetaHandler(ICompanySettingsDbContext db) => _db = db;

    public async Task<CompanyLogoDto> Handle(GetCompanyLogoMetaQuery request, CancellationToken cancellationToken)
    {
        var defaults = await _db.CompanyDefaults.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return defaults is not null && !string.IsNullOrWhiteSpace(defaults.LogoObjectKey)
            ? new CompanyLogoDto(true, defaults.LogoFileName, defaults.LogoContentType)
            : new CompanyLogoDto(false, null, null);
    }
}

public sealed record DownloadCompanyLogoQuery : IRequest<CompanyLogoDownload?>, ICompanySettingsRequest;

public sealed class DownloadCompanyLogoHandler : IRequestHandler<DownloadCompanyLogoQuery, CompanyLogoDownload?>
{
    private readonly ICompanySettingsDbContext _db;
    private readonly IFileStorageService _storage;

    public DownloadCompanyLogoHandler(ICompanySettingsDbContext db, IFileStorageService storage)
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

public sealed record UploadCompanyLogoCommand(
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : IRequest<CompanyLogoDto>, ICompanySettingsRequest;

public sealed class UploadCompanyLogoHandler : IRequestHandler<UploadCompanyLogoCommand, CompanyLogoDto>
{
    private readonly ICompanySettingsDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<UploadCompanyLogoHandler> _logger;

    public UploadCompanyLogoHandler(
        ICompanySettingsDbContext db,
        IFileStorageService storage,
        ILogger<UploadCompanyLogoHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<CompanyLogoDto> Handle(UploadCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        var uploadRequest = new FileUploadRequest(
            Area: StorageArea.Branding,
            Content: request.Content,
            FileName: request.FileName,
            ContentType: request.ContentType,
            Length: request.Length,
            SubPath: "logo");

        FileValidator.Validate(uploadRequest, FileValidationPresets.Image);

        var stored = await _storage.UploadAsync(uploadRequest, cancellationToken);
        string? previousObjectKey = null;

        try
        {
            var defaults = await _db.CompanyDefaults.FirstOrDefaultAsync(cancellationToken);
            if (defaults is null)
            {
                defaults = new CompanyDefaults(Guid.NewGuid());
                _db.CompanyDefaults.Add(defaults);
            }
            else
            {
                previousObjectKey = defaults.LogoObjectKey;
            }

            defaults.SetLogo(stored.ObjectKey, stored.OriginalFileName, stored.ContentType);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            try
            {
                await _storage.DeleteAsync(stored.ObjectKey, CancellationToken.None);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogWarning(
                    cleanupEx,
                    "Failed compensating MinIO delete for company logo '{ObjectKey}' after DB error.",
                    stored.ObjectKey);
            }

            throw;
        }

        if (!string.IsNullOrWhiteSpace(previousObjectKey) && previousObjectKey != stored.ObjectKey)
        {
            await DeleteQuietlyAsync(previousObjectKey, cancellationToken);
        }

        return new CompanyLogoDto(true, stored.OriginalFileName, stored.ContentType);
    }

    private async Task DeleteQuietlyAsync(string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            await _storage.DeleteAsync(objectKey, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Direct MinIO delete failed for previous logo '{ObjectKey}'; scheduling retry.", objectKey);
            await _storage.ScheduleDeleteAsync(objectKey, cancellationToken);
        }
    }
}

public sealed record DeleteCompanyLogoCommand : IRequest<bool>, ICompanySettingsRequest;

public sealed class DeleteCompanyLogoHandler : IRequestHandler<DeleteCompanyLogoCommand, bool>
{
    private readonly ICompanySettingsDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<DeleteCompanyLogoHandler> _logger;

    public DeleteCompanyLogoHandler(
        ICompanySettingsDbContext db,
        IFileStorageService storage,
        ILogger<DeleteCompanyLogoHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteCompanyLogoCommand request, CancellationToken cancellationToken)
    {
        var defaults = await _db.CompanyDefaults.FirstOrDefaultAsync(cancellationToken);
        if (defaults is null || string.IsNullOrWhiteSpace(defaults.LogoObjectKey))
        {
            return false;
        }

        var objectKey = defaults.LogoObjectKey;
        defaults.ClearLogo();
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _storage.DeleteAsync(objectKey, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Direct MinIO delete failed for logo '{ObjectKey}'; scheduling retry.", objectKey);
            await _storage.ScheduleDeleteAsync(objectKey, cancellationToken);
        }

        return true;
    }
}
