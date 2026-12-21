using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.ProductImages.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.ProductImages.Queries.ListProductImages;

public sealed class ListProductImagesQueryHandler : IQueryHandler<ListProductImagesQuery, IReadOnlyList<ProductImageDto>>
{
    private readonly IInventoryDbContext _db;

    public ListProductImagesQueryHandler(IInventoryDbContext db) => _db = db;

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
