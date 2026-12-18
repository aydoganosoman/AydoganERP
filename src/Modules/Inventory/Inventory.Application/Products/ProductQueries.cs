using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Products;

internal static class ProductSearch
{
    /// <summary>Case-insensitive match on name, code or barcode.</summary>
    public static IQueryable<Product> Matching(this IQueryable<Product> products, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return products;

        var pattern = "%" + search.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        return products.Where(p =>
            EF.Functions.Like(p.Name.ToLower(), pattern, "\\")
            || EF.Functions.Like(p.Sku.ToLower(), pattern, "\\")
            || p.Barcodes.Any(b => EF.Functions.Like(b.Value.ToLower(), pattern, "\\"))
        );
    }
}

public record ListProductsQuery(
    string? Search = null,
    bool? IsActive = null,
    bool? TrackSerial = null,
    int Page = 1,
    int PageSize = 20
) : IRequest<PagedResult<ProductDto>>, IInventoryRequest;

public class ListProductsValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(100);
    }
}

public class ListProductsHandler(IInventoryDbContext db) : IRequestHandler<ListProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(ListProductsQuery request, CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking().Matching(request.Search);

        if (request.IsActive.HasValue)
            query = query.Where(p => p.IsActive == request.IsActive.Value);
        if (request.TrackSerial.HasValue)
            query = query.Where(p => p.TrackSerial == request.TrackSerial.Value);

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

/// <summary>Active products for picking on invoice and despatch lines; at most 20.</summary>
public record LookupProductsQuery(string? Search = null) : IRequest<IReadOnlyList<ProductLookupDto>>, IInventoryRequest;

public class LookupProductsValidator : AbstractValidator<LookupProductsQuery>
{
    public LookupProductsValidator()
    {
        RuleFor(q => q.Search).MaximumLength(100);
    }
}

public class LookupProductsHandler(IInventoryDbContext db) : IRequestHandler<LookupProductsQuery, IReadOnlyList<ProductLookupDto>>
{
    public const int Limit = 20;

    public async Task<IReadOnlyList<ProductLookupDto>> Handle(LookupProductsQuery request, CancellationToken cancellationToken) =>
        await db
            .Products.AsNoTracking()
            .Where(p => p.IsActive)
            .Matching(request.Search)
            .OrderBy(p => p.Name)
            .Take(Limit)
            .Select(p => new ProductLookupDto(
                p.Id,
                p.Sku,
                p.Name,
                p.Barcodes.Where(b => b.ProductUnitId == null).OrderByDescending(b => b.IsPrimary).Select(b => b.Value).FirstOrDefault(),
                p.UnitCode,
                p.SalesPrice,
                p.PriceIncludesVat,
                p.SalesVatRate,
                p.PurchasePrice,
                p.PurchaseVatRate,
                p.VatExemptionCode,
                p.WithholdingCode,
                p.Currency
            ))
            .ToListAsync(cancellationToken);
}


/// <summary>The active product that owns a scanned barcode, shaped for a document line in the unit the barcode belongs to.</summary>
public record ScanProductQuery(string Code) : IRequest<ProductLookupDto>, IInventoryRequest;

public class ScanProductValidator : AbstractValidator<ScanProductQuery>
{
    public ScanProductValidator()
    {
        RuleFor(q => q.Code).NotEmpty().MaximumLength(100);
    }
}

public class ScanProductHandler(IInventoryDbContext db) : IRequestHandler<ScanProductQuery, ProductLookupDto>
{
    public async Task<ProductLookupDto> Handle(ScanProductQuery request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var barcode =
            await db.ProductBarcodes.AsNoTracking().FirstOrDefaultAsync(b => b.Value == code, cancellationToken)
            ?? throw new NotFoundException("Barkod", code);

        var product =
            await db.Products.AsNoTracking().Include(p => p.Units).FirstOrDefaultAsync(p => p.Id == barcode.ProductId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException("Barkod", code);

        // A further unit's barcode brings that unit's code and price; the base unit's brings the card's own.
        var unit = barcode.ProductUnitId is { } unitId ? product.Units.FirstOrDefault(u => u.Id == unitId) : null;

        return new ProductLookupDto(
            product.Id,
            product.Sku,
            product.Name,
            code,
            unit?.UnitCode ?? product.UnitCode,
            unit?.SalesPrice ?? product.SalesPrice,
            product.PriceIncludesVat,
            product.SalesVatRate,
            unit?.PurchasePrice ?? product.PurchasePrice,
            product.PurchaseVatRate,
            product.VatExemptionCode,
            product.WithholdingCode,
            product.Currency
        );
    }
}
