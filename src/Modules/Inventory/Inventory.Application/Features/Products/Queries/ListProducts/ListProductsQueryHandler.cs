using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Common;
using Inventory.Application.Features.Products.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Products.Queries.ListProducts;

public class ListProductsQueryHandler(IInventoryDbContext db) : IQueryHandler<ListProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking().Matching(request.Search);

        if (request.IsActive.HasValue)
            query = query.Where(p => p.IsActive == request.IsActive.Value);
        if (request.TrackSerial.HasValue)
            query = query.Where(p => p.TrackSerial == request.TrackSerial.Value);
        if (request.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == request.CategoryId.Value);

        var total = await query.CountAsync(cancellationToken);
        var products = await query
            .Include(p => p.Units)
            .Include(p => p.Barcodes)
            .OrderBy(p => p.Sku)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(products.Select(ProductDto.From).ToList(), request.Page, request.PageSize, total);
    }
}
