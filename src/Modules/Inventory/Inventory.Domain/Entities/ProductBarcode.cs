using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>The kinds of barcode a product unit can carry; Other is a hand-entered value of a kind the system does not know.</summary>
public enum BarcodeSymbology
{
    Other = 0,
    Ean13 = 1,
    Ean8 = 2,
    UpcA = 3,
    Code128 = 4,
    Code39 = 5,
    Itf14 = 6,
    QrCode = 7,
    DataMatrix = 8,
}

/// <summary>A barcode of a product's unit. The value is unique within the company, so scanning it finds one product and one unit.</summary>
public class ProductBarcode : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; private set; }

    /// <summary>The additional unit this barcode belongs to; null for the product's base unit.</summary>
    public Guid? ProductUnitId { get; private set; }
    public string Value { get; private set; } = null!;
    public BarcodeSymbology Symbology { get; private set; }

    /// <summary>The barcode shown first and printed on labels; one per unit.</summary>
    public bool IsPrimary { get; private set; }

    private ProductBarcode() { }

    internal ProductBarcode(Guid id, Guid productId, ProductBarcodeInput input)
    {
        Id = id;
        ProductId = productId;
        Apply(input);
    }

    internal void Apply(ProductBarcodeInput input)
    {
        ProductUnitId = input.UnitId;
        Value = input.Value;
        Symbology = input.Symbology;
        IsPrimary = input.IsPrimary;
    }
}

/// <summary>A barcode as the client sends it; UnitId is null for the base unit.</summary>
public sealed record ProductBarcodeInput(Guid? UnitId, string Value, BarcodeSymbology Symbology, bool IsPrimary);
