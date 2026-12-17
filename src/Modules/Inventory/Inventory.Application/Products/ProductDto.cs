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
    int StockQuantity,
    bool IsActive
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
            p.IsActive
        );
}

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
    string? VatExemptionCode,
    string? WithholdingCode,
    CurrencyCode Currency
);
