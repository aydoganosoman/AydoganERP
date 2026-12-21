using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Application.Features.ProductImages.Commands.DeleteProductImage;

public sealed class DeleteProductImageCommandHandler : ICommandHandler<DeleteProductImageCommand, bool>
{
    private readonly IInventoryDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<DeleteProductImageCommandHandler> _logger;

    public DeleteProductImageCommandHandler(
        IInventoryDbContext db,
        IFileStorageService storage,
        ILogger<DeleteProductImageCommandHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteProductImageCommand request, CancellationToken cancellationToken)
    {
        var image = await _db.ProductImages
            .FirstOrDefaultAsync(i => i.ProductId == request.ProductId && i.Id == request.ImageId, cancellationToken)
            ?? throw new NotFoundException(nameof(ProductImage), request.ImageId);

        var objectKey = image.ObjectKey;
        var wasPrimary = image.IsPrimary;

        _db.ProductImages.Remove(image);

        if (wasPrimary)
        {
            var nextPrimary = await _db.ProductImages
                .Where(i => i.ProductId == request.ProductId && i.Id != image.Id)
                .OrderBy(i => i.SortOrder)
                .ThenBy(i => i.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            nextPrimary?.SetPrimary(true);
        }

        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _storage.DeleteAsync(objectKey, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Direct MinIO delete failed for '{ObjectKey}'; scheduling async retry.",
                objectKey);
            await _storage.ScheduleDeleteAsync(objectKey, cancellationToken);
        }

        return true;
    }
}
