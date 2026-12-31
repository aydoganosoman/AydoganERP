using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Products.Dtos;

public record ProductDto(
    Guid Id,
    [property: ApiField(Sortable = true)] string Name,
    string? Name2,
    [property: ApiField(Sortable = true)] string Sku,
    string? Description,
    string? Barcode,
    [property: ApiField(Filterable = true)] string UnitCode,
    [property: ApiField(Filterable = true)] ProductType ProductType,
    [property: ApiField(Filterable = true)] Guid? CategoryId,
    [property: ApiField(Sortable = true, Filterable = true)] string? Brand,
    string? Gtip,
    [property: ApiField(Sortable = true)] decimal PurchasePrice,
    [property: ApiField(Sortable = true)] decimal SalesPrice,
    string Currency,
    bool PriceIncludesVat,
    decimal PurchaseVatRate,
    decimal SalesVatRate,
    string? VatExemptionCode,
    string? WithholdingCode,
    [property: ApiField(Filterable = true)] bool TrackSerial,
    [property: ApiField(Filterable = true)] bool TrackLot,
    [property: ApiField(Sortable = true)] decimal StockQuantity,
    [property: ApiField(Sortable = true, Filterable = true)] bool IsActive,
    IReadOnlyList<ProductUnitDto> Units,
    IReadOnlyList<ProductBarcodeDto> Barcodes,
    [property: ApiField(Filterable = true)] Guid? BrandId = null,
    IReadOnlyList<ProductPriceDto>? Prices = null,
    [property: ApiField(SourceModule = "SystemReference", Freshness = DataFreshness.Realtime, Filterable = true)]
        string? OriginCountryCode = null,
    [property: ApiField(SourceModule = "SystemReference", Freshness = DataFreshness.Realtime)]
        string? OriginCountryName = null
)
{
    public static ProductDto From(Product p)
    {
        var orderedPrices = p.Prices
            .OrderBy(pr => pr.UnitCode)
            .ThenBy(pr => pr.Direction)
            .ThenByDescending(pr => pr.IsDefault)
            .ThenBy(pr => pr.PriceName)
            .Select(ProductPriceDto.From)
            .ToList();

        return new(
            p.Id,
            p.Name,
            p.Name2,
            p.Sku,
            p.Description,
            p.Barcode,
            p.UnitCode,
            p.ProductType,
            p.CategoryId,
            p.Brand,
            p.Gtip,
            p.PurchasePrice,
            p.SalesPrice,
            p.Currency,
            p.PriceIncludesVat,
            p.PurchaseVatRate,
            p.SalesVatRate,
            p.VatExemptionCode,
            p.WithholdingCode,
            p.TrackSerial,
            p.TrackLot,
            p.StockQuantity,
            p.IsActive,
            p.Units.OrderBy(u => u.Multiplier).ThenBy(u => u.UnitCode)
                .Select(u => new ProductUnitDto(
                    u.Id,
                    u.UnitCode,
                    u.Multiplier,
                    u.SalesPrice,
                    u.PurchasePrice,
                    orderedPrices.Where(pr => pr.UnitId == u.Id).ToList()))
                .ToList(),
            p.Barcodes.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.Value)
                .Select(b => new ProductBarcodeDto(b.Id, b.ProductUnitId, b.Value, b.Symbology, b.IsPrimary))
                .ToList(),
            p.BrandId,
            orderedPrices,
            p.OriginCountryCode,
            p.OriginCountryName
        );
    }
}

/// <summary>An additional unit of a product; the base unit is the product's own UnitCode and prices.</summary>
public record ProductUnitDto(
    Guid Id,
    string UnitCode,
    decimal Multiplier,
    decimal SalesPrice,
    decimal PurchasePrice,
    IReadOnlyList<ProductPriceDto>? Prices = null);

/// <summary>A barcode of the base unit (UnitId null) or of an additional unit.</summary>
public record ProductBarcodeDto(Guid Id, Guid? UnitId, string Value, BarcodeSymbology Symbology, bool IsPrimary);
