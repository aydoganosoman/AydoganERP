using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;

namespace Inventory.Application.Products;

public record ProductDto(
    Guid Id,
    string Name,
    string? Name2,
    string Sku,
    string? Description,
    string? Barcode,
    string UnitCode,
    ProductType ProductType,
    Guid? CategoryId,
    string? Brand,
    string? Gtip,
    decimal PurchasePrice,
    decimal SalesPrice,
    CurrencyCode Currency,
    bool PriceIncludesVat,
    decimal PurchaseVatRate,
    decimal SalesVatRate,
    string? VatExemptionCode,
    string? WithholdingCode,
    bool TrackSerial,
    bool TrackLot,
    decimal StockQuantity,
    bool IsActive,
    IReadOnlyList<ProductUnitDto> Units,
    IReadOnlyList<ProductBarcodeDto> Barcodes
)
{
    public static ProductDto From(Product p) =>
        new(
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
            p.Units.OrderBy(u => u.Multiplier).ThenBy(u => u.UnitCode).Select(u => new ProductUnitDto(u.Id, u.UnitCode, u.Multiplier, u.SalesPrice, u.PurchasePrice)).ToList(),
            p.Barcodes.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.Value).Select(b => new ProductBarcodeDto(b.Id, b.ProductUnitId, b.Value, b.Symbology, b.IsPrimary)).ToList()
        );
}

/// <summary>An additional unit of a product; the base unit is the product's own UnitCode and prices.</summary>
public record ProductUnitDto(Guid Id, string UnitCode, decimal Multiplier, decimal SalesPrice, decimal PurchasePrice);

/// <summary>A barcode of the base unit (UnitId null) or of an additional unit.</summary>
public record ProductBarcodeDto(Guid Id, Guid? UnitId, string Value, BarcodeSymbology Symbology, bool IsPrimary);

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
    CurrencyCode Currency
);
