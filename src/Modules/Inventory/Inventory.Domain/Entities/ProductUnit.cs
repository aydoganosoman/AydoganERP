using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

/// <summary>
/// An additional unit a product is sold or bought in, e.g. a carton of twelve pieces. The product's own unit is its base
/// unit: stock is kept in it, and this unit's multiplier says how many base units one of this unit holds.
/// </summary>
public class ProductUnit : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; private set; }

    /// <summary>UN/ECE Rec 20 unit code as GİB expects on e-documents (BX, CT, PA...).</summary>
    public string UnitCode { get; private set; } = null!;

    /// <summary>How many base units this unit holds; 12 for a carton of twelve pieces.</summary>
    public decimal Multiplier { get; private set; }

    /// <summary>Price of one of this unit; it is not derived from the base unit's price.</summary>
    public decimal SalesPrice { get; private set; }
    public decimal PurchasePrice { get; private set; }

    private ProductUnit() { }

    internal ProductUnit(Guid id, Guid productId, ProductUnitInput input)
    {
        Id = id;
        ProductId = productId;
        Apply(input);
    }

    internal void Apply(ProductUnitInput input)
    {
        UnitCode = input.UnitCode;
        Multiplier = input.Multiplier;
        SalesPrice = input.SalesPrice;
        PurchasePrice = input.PurchasePrice;
    }
}

/// <summary>One additional unit of a product as the client sends it; the id is chosen by the client so barcodes can refer to it.</summary>
public sealed record ProductUnitInput(Guid Id, string UnitCode, decimal Multiplier, decimal SalesPrice, decimal PurchasePrice);
