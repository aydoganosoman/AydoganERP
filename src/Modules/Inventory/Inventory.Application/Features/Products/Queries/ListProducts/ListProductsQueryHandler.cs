using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Common;
using Inventory.Application.Features.Products.Dtos;
using Inventory.Domain.Entities;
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
        if (request.ProductType.HasValue)
            query = query.Where(p => p.ProductType == request.ProductType.Value);
        if (request.BrandId.HasValue)
            query = query.Where(p => p.BrandId == request.BrandId.Value);
        if (!string.IsNullOrWhiteSpace(request.Brand))
        {
            var brand = request.Brand.Trim().ToLowerInvariant();
            query = query.Where(p => p.Brand != null && p.Brand.ToLower() == brand);
        }
        if (!string.IsNullOrWhiteSpace(request.UnitCode))
        {
            var unitCode = request.UnitCode.Trim().ToUpperInvariant();
            query = query.Where(p => p.UnitCode == unitCode);
        }
        if (!string.IsNullOrWhiteSpace(request.StockState))
        {
            var state = request.StockState.Trim().ToLowerInvariant();
            if (state == "instock")
                query = query.Where(p => p.StockQuantity > 0);
            else if (state == "outstock")
                query = query.Where(p => p.StockQuantity <= 0);
        }
        if (request.TrackLot.HasValue)
            query = query.Where(p => p.TrackLot == request.TrackLot.Value);
        if (!string.IsNullOrWhiteSpace(request.OriginCountryCode))
        {
            var originCountryCode = request.OriginCountryCode.Trim().ToUpperInvariant();
            query = query.Where(p => p.OriginCountryCode == originCountryCode);
        }

        var total = await query.CountAsync(cancellationToken);
        var ordered = ApplySorting(query, request.SortBy, request.SortDesc);
        var products = await ordered
            .Include(p => p.Units)
            .Include(p => p.Barcodes)
            .Include(p => p.Prices)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(products.Select(ProductDto.From).ToList(), request.Page, request.PageSize, total);
    }

    private static IOrderedQueryable<Product> ApplySorting(IQueryable<Product> query, string? sortBy, bool sortDesc) =>
        (sortBy?.Trim().ToLowerInvariant(), sortDesc) switch
        {
            ("name", false) => query.OrderBy(p => p.Name).ThenBy(p => p.Sku),
            ("name", true) => query.OrderByDescending(p => p.Name).ThenBy(p => p.Sku),
            ("brand", false) => query.OrderBy(p => p.Brand).ThenBy(p => p.Sku),
            ("brand", true) => query.OrderByDescending(p => p.Brand).ThenBy(p => p.Sku),
            ("stockquantity", false) => query.OrderBy(p => p.StockQuantity).ThenBy(p => p.Sku),
            ("stockquantity", true) => query.OrderByDescending(p => p.StockQuantity).ThenBy(p => p.Sku),
            ("salesprice", false) => query.OrderBy(p => p.SalesPrice).ThenBy(p => p.Sku),
            ("salesprice", true) => query.OrderByDescending(p => p.SalesPrice).ThenBy(p => p.Sku),
            ("purchaseprice", false) => query.OrderBy(p => p.PurchasePrice).ThenBy(p => p.Sku),
            ("purchaseprice", true) => query.OrderByDescending(p => p.PurchasePrice).ThenBy(p => p.Sku),
            ("isactive", false) => query.OrderBy(p => p.IsActive).ThenBy(p => p.Sku),
            ("isactive", true) => query.OrderByDescending(p => p.IsActive).ThenBy(p => p.Sku),
            ("sku", true) => query.OrderByDescending(p => p.Sku),
            _ => query.OrderBy(p => p.Sku)
        };
}
