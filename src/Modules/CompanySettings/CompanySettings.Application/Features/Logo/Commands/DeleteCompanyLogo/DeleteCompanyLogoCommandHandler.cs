using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CompanySettings.Application.Features.Logo.Commands.DeleteCompanyLogo;

public sealed class DeleteCompanyLogoCommandHandler : ICommandHandler<DeleteCompanyLogoCommand, bool>
{
    private readonly ICompanySettingsDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<DeleteCompanyLogoCommandHandler> _logger;

    public DeleteCompanyLogoCommandHandler(
        ICompanySettingsDbContext db,
        IFileStorageService storage,
        ILogger<DeleteCompanyLogoCommandHandler> logger)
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
