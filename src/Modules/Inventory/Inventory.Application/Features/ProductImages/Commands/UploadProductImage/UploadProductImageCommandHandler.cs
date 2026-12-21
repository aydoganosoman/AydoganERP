using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Application.Features.ProductImages.Commands.UploadProductImage;

public sealed class UploadProductImageCommandHandler : ICommandHandler<UploadProductImageCommand, ProductImageDto>
{
    private readonly IInventoryDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<UploadProductImageCommandHandler> _logger;

    public UploadProductImageCommandHandler(
        IInventoryDbContext db,
        IFileStorageService storage,
        ILogger<UploadProductImageCommandHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<ProductImageDto> Handle(UploadProductImageCommand request, CancellationToken cancellationToken)
    {
        var productExists = await _db.Products.AsNoTracking().AnyAsync(p => p.Id == request.ProductId, cancellationToken);
        if (!productExists)
        {
            throw new NotFoundException(nameof(Product), request.ProductId);
        }

        var uploadRequest = new FileUploadRequest(
            Area: StorageArea.Products,
            Content: request.Content,
            FileName: request.FileName,
            ContentType: request.ContentType,
            Length: request.Length,
            SubPath: request.ProductId.ToString("D"));

        FileValidator.Validate(uploadRequest, FileValidationPresets.Image);

        var stored = await _storage.UploadAsync(uploadRequest, cancellationToken);

        try
        {
            var existingCount = await _db.ProductImages
                .CountAsync(i => i.ProductId == request.ProductId, cancellationToken);

            var image = new ProductImage(
                id: Guid.NewGuid(),
                productId: request.ProductId,
                objectKey: stored.ObjectKey,
                originalFileName: stored.OriginalFileName,
                contentType: stored.ContentType,
                sizeBytes: stored.SizeBytes,
                isPrimary: existingCount == 0,
                sortOrder: existingCount);

            _db.ProductImages.Add(image);
            await _db.SaveChangesAsync(cancellationToken);

            return ProductImageDto.From(image);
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
                    "Failed compensating MinIO delete for '{ObjectKey}' after DB error.",
                    stored.ObjectKey);
            }

            throw;
        }
    }
}
