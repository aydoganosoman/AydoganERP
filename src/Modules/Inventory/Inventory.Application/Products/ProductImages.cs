using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Inventory.Application.Products;

public sealed record ProductImageDto(
    Guid Id,
    Guid ProductId,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    bool IsPrimary,
    int SortOrder,
    DateTime CreatedAt)
{
    public static ProductImageDto From(ProductImage image) => new(
        image.Id,
        image.ProductId,
        image.OriginalFileName,
        image.ContentType,
        image.SizeBytes,
        image.IsPrimary,
        image.SortOrder,
        image.CreatedAt);
}

public sealed record ListProductImagesQuery(Guid ProductId) : IRequest<IReadOnlyList<ProductImageDto>>, IInventoryRequest;

public sealed class ListProductImagesHandler : IRequestHandler<ListProductImagesQuery, IReadOnlyList<ProductImageDto>>
{
    private readonly IInventoryDbContext _db;

    public ListProductImagesHandler(IInventoryDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductImageDto>> Handle(ListProductImagesQuery request, CancellationToken cancellationToken)
    {
        var exists = await _db.Products.AsNoTracking().AnyAsync(p => p.Id == request.ProductId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException(nameof(Product), request.ProductId);
        }

        var images = await _db.ProductImages.AsNoTracking()
            .Where(i => i.ProductId == request.ProductId)
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

        return images.Select(ProductImageDto.From).ToList();
    }
}

public sealed record UploadProductImageCommand(
    Guid ProductId,
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : IRequest<ProductImageDto>, IInventoryRequest;

public sealed class UploadProductImageHandler : IRequestHandler<UploadProductImageCommand, ProductImageDto>
{
    private readonly IInventoryDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<UploadProductImageHandler> _logger;

    public UploadProductImageHandler(
        IInventoryDbContext db,
        IFileStorageService storage,
        ILogger<UploadProductImageHandler> logger)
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

public sealed record ProductImageDownload(ProductImageDto Meta, FileDownloadResult? File);

public sealed record DownloadProductImageQuery(Guid ProductId, Guid ImageId) : IRequest<ProductImageDownload>, IInventoryRequest;

public sealed class DownloadProductImageHandler : IRequestHandler<DownloadProductImageQuery, ProductImageDownload>
{
    private readonly IInventoryDbContext _db;
    private readonly IFileStorageService _storage;

    public DownloadProductImageHandler(IInventoryDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<ProductImageDownload> Handle(DownloadProductImageQuery request, CancellationToken cancellationToken)
    {
        var image = await _db.ProductImages.AsNoTracking()
            .FirstOrDefaultAsync(i => i.ProductId == request.ProductId && i.Id == request.ImageId, cancellationToken)
            ?? throw new NotFoundException(nameof(ProductImage), request.ImageId);

        var file = await _storage.DownloadAsync(image.ObjectKey, cancellationToken);
        return new ProductImageDownload(ProductImageDto.From(image), file);
    }
}

public sealed record SetPrimaryProductImageCommand(Guid ProductId, Guid ImageId) : IRequest<ProductImageDto>, IInventoryRequest;

public sealed class SetPrimaryProductImageHandler : IRequestHandler<SetPrimaryProductImageCommand, ProductImageDto>
{
    private readonly IInventoryDbContext _db;

    public SetPrimaryProductImageHandler(IInventoryDbContext db) => _db = db;

    public async Task<ProductImageDto> Handle(SetPrimaryProductImageCommand request, CancellationToken cancellationToken)
    {
        var images = await _db.ProductImages
            .Where(i => i.ProductId == request.ProductId)
            .ToListAsync(cancellationToken);

        var target = images.FirstOrDefault(i => i.Id == request.ImageId)
            ?? throw new NotFoundException(nameof(ProductImage), request.ImageId);

        foreach (var img in images)
        {
            img.SetPrimary(img.Id == target.Id);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ProductImageDto.From(target);
    }
}

public sealed record DeleteProductImageCommand(Guid ProductId, Guid ImageId) : IRequest<bool>, IInventoryRequest;

public sealed class DeleteProductImageHandler : IRequestHandler<DeleteProductImageCommand, bool>
{
    private readonly IInventoryDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<DeleteProductImageHandler> _logger;

    public DeleteProductImageHandler(
        IInventoryDbContext db,
        IFileStorageService storage,
        ILogger<DeleteProductImageHandler> logger)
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
