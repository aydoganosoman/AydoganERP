using BuildingBlocks.Domain.Interfaces;
using Inventory.Application.Abstractions;
using BuildingBlocks.Application.Messaging;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Products;

public record ListProductsQuery(bool? IsActive = null) : IRequest<IReadOnlyList<ProductDto>>, IInventoryRequest;

public class ListProductsHandler : IRequestHandler<ListProductsQuery, IReadOnlyList<ProductDto>>
{
    private readonly IInventoryDbContext _db;

    public ListProductsHandler(IInventoryDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProductDto>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Products.AsNoTracking();

        if (request.IsActive.HasValue)
            query = query.Where(p => p.IsActive == request.IsActive.Value);

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto(p.Id, p.Name, p.Sku, p.Description, p.Barcode,
                p.Unit, p.ProductType, p.CategoryId, p.Price, p.StockQuantity, p.IsActive))
            .ToListAsync(cancellationToken);
    }
}
