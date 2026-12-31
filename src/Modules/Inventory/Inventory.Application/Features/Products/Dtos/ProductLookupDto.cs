using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Products.Dtos;

/// <summary>One unit a product is sold in, for a line's unit picker: the base unit has multiplier 1.</summary>
public record ProductUnitLookupDto(
    string UnitCode,
    decimal Multiplier,
    decimal SalesPrice,
    decimal PurchasePrice,
    IReadOnlyList<ProductPriceDto>? Prices = null);

/// <summary>One barcode of a product and the unit code it selects when chosen.</summary>
public record ProductBarcodeLookupDto(string Value, string UnitCode, bool IsPrimary);

/// <summary>What an invoice or despatch line needs to fill itself from a product.</summary>
public record ProductLookupDto(
    Guid Id,
    string Sku,
    string Name,
    string? Barcode,
    string UnitCode,
    decimal SalesPrice,
    bool PriceIncludesVat,
    decimal SalesVatRate,
    decimal PurchasePrice,
    decimal PurchaseVatRate,
    string? VatExemptionCode,
    string? WithholdingCode,
    string Currency,
    decimal StockQuantity,
    IReadOnlyList<ProductUnitLookupDto> Units,
    IReadOnlyList<ProductBarcodeLookupDto> Barcodes,
    IReadOnlyList<ProductPriceDto>? Prices = null,
    string? OriginCountryCode = null,
    string? OriginCountryName = null
)
{
    /// <summary>
    /// The lookup row of a product in one of its units: the given unit code and prices are the ones the row opens with,
    /// <paramref name="units"/> are the card's further units (base unit listed first with multiplier 1), and
    /// <paramref name="barcodes"/> are all barcodes ordered by primary first, then value.
    /// </summary>
    public static ProductLookupDto Of(
        Product p,
        string? barcode,
        string unitCode,
        decimal salesPrice,
        decimal purchasePrice,
        IEnumerable<ProductUnit> units,
        IEnumerable<ProductBarcode>? barcodes = null,
        IEnumerable<ProductPrice>? prices = null
    )
    {
        var unitList = units as IReadOnlyList<ProductUnit> ?? units.ToList();
        var unitCodesById = unitList.ToDictionary(u => u.Id, u => u.UnitCode);
        var barcodeDtos = (barcodes ?? p.Barcodes)
            .OrderByDescending(b => b.IsPrimary)
            .ThenBy(b => b.Value)
            .Select(b => new ProductBarcodeLookupDto(
                b.Value,
                b.ProductUnitId is { } unitId && unitCodesById.TryGetValue(unitId, out var code) ? code : p.UnitCode,
                b.IsPrimary
            ))
            .ToList();

        var priceDtos = (prices ?? p.Prices)
            .OrderBy(pr => pr.UnitCode)
            .ThenBy(pr => pr.Direction)
            .ThenByDescending(pr => pr.IsDefault)
            .ThenBy(pr => pr.PriceName)
            .Select(ProductPriceDto.From)
            .ToList();

        return new(
            p.Id,
            p.Sku,
            p.Name,
            barcode,
            unitCode,
            salesPrice,
            p.PriceIncludesVat,
            p.SalesVatRate,
            purchasePrice,
            p.PurchaseVatRate,
            p.VatExemptionCode,
            p.WithholdingCode,
            p.Currency,
            p.StockQuantity,
            unitList
                .Select(u => new ProductUnitLookupDto(
                    u.UnitCode,
                    u.Multiplier,
                    u.SalesPrice,
                    u.PurchasePrice,
                    priceDtos.Where(pr => pr.UnitId == u.Id).ToList()))
                .Prepend(new ProductUnitLookupDto(
                    p.UnitCode,
                    1,
                    p.SalesPrice,
                    p.PurchasePrice,
                    priceDtos.Where(pr => pr.UnitId is null).ToList()))
                .ToList(),
            barcodeDtos,
            priceDtos,
            p.OriginCountryCode,
            p.OriginCountryName
        );
    }
}
