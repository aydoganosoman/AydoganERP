using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Common;
using Inventory.Application.Features.Products.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Products.Queries.LookupProducts;

public class LookupProductsQueryHandler(IInventoryDbContext db) : IQueryHandler<LookupProductsQuery, IReadOnlyList<ProductLookupDto>>
{
    public const int Limit = 20;

    public async Task<IReadOnlyList<ProductLookupDto>> Handle(LookupProductsQuery request, CancellationToken cancellationToken)
    {
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? null : request.Currency.Trim().ToUpperInvariant();

        var products = await db
            .Products.AsNoTracking()
            .Where(p => p.IsActive)
            .Matching(request.Search)
            .OrderBy(p => p.Name)
            .Take(Limit)
            .Select(p => new
            {
                Product = p,
                Barcode = p.Barcodes.Where(b => b.ProductUnitId == null).OrderByDescending(b => b.IsPrimary).ThenBy(b => b.Value).Select(b => b.Value).FirstOrDefault(),
                Units = p.Units.OrderBy(u => u.Multiplier).ToList(),
                Barcodes = p.Barcodes.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.Value).ToList(),
                Prices = p.Prices.Where(pr =>
                    (!request.PriceListId.HasValue || pr.PriceListId == request.PriceListId.Value)
                    && (!request.Direction.HasValue || pr.Direction == request.Direction.Value)
                    && (currency == null || pr.Currency == currency))
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return products
            .Select(p => ProductLookupDto.Of(p.Product, p.Barcode, p.Product.UnitCode, p.Product.SalesPrice, p.Product.PurchasePrice, p.Units, p.Barcodes, p.Prices))
            .ToList();
    }
}
