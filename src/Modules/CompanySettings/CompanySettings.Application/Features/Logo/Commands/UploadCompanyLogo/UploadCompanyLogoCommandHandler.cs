using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.Logo.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CompanySettings.Application.Features.Logo.Commands.UploadCompanyLogo;

public sealed class UploadCompanyLogoCommandHandler : ICommandHandler<UploadCompanyLogoCommand, CompanyLogoDto>
{
    private readonly ICompanySettingsDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<UploadCompanyLogoCommandHandler> _logger;

    public UploadCompanyLogoCommandHandler(
        ICompanySettingsDbContext db,
        IFileStorageService storage,
        ILogger<UploadCompanyLogoCommandHandler> logger)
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
