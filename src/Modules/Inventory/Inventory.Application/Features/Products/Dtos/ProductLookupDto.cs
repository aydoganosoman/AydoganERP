using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Products.Dtos;

/// <summary>One unit a product is sold in, for a line's unit picker: the base unit has multiplier 1.</summary>
public record ProductUnitLookupDto(string UnitCode, decimal Multiplier, decimal SalesPrice, decimal PurchasePrice);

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
    CurrencyCode Currency,
    IReadOnlyList<ProductUnitLookupDto> Units
)
{
    /// <summary>
    /// The lookup row of a product in one of its units: the given unit code and prices are the ones the row opens with, and
    /// <paramref name="units"/> are the card's further units. The base unit is listed first, with multiplier 1.
    /// </summary>
    public static ProductLookupDto Of(Product p, string? barcode, string unitCode, decimal salesPrice, decimal purchasePrice, IEnumerable<ProductUnit> units) =>
        new(
            p.Id, p.Sku, p.Name, barcode, unitCode, salesPrice, p.PriceIncludesVat, p.SalesVatRate, purchasePrice, p.PurchaseVatRate,
            p.VatExemptionCode, p.WithholdingCode, p.Currency,
            units.Select(u => new ProductUnitLookupDto(u.UnitCode, u.Multiplier, u.SalesPrice, u.PurchasePrice))
                .Prepend(new ProductUnitLookupDto(p.UnitCode, 1, p.SalesPrice, p.PurchasePrice))
                .ToList());
}
