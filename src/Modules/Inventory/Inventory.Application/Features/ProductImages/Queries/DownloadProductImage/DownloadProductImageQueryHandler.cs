using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.ProductImages.Queries.DownloadProductImage;

public sealed class DownloadProductImageQueryHandler : IQueryHandler<DownloadProductImageQuery, ProductImageDownload>
{
    private readonly IInventoryDbContext _db;
    private readonly IFileStorageService _storage;

    public DownloadProductImageQueryHandler(IInventoryDbContext db, IFileStorageService storage)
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
