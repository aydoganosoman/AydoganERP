using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

public enum StockMovementType
{
    Purchase = 0,
    Sale = 1,
    ReturnFromCustomer = 2,
    ReturnToSupplier = 3,
    Adjustment = 4,
    Transfer = 5
}

public class StockMovement : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; private set; }
    /// <summary>Change of stock in the product's base unit.</summary>
    public decimal Quantity { get; private set; }

    /// <summary>The unit the quantity was entered in; null when it was the base unit.</summary>
    public string? UnitCode { get; private set; }

    /// <summary>The quantity as entered, in <see cref="UnitCode"/>; null when it was the base unit.</summary>
    public decimal? UnitQuantity { get; private set; }
    public StockMovementType MovementType { get; private set; }
    public string? ReferenceDocument { get; private set; }
    public string? Notes { get; private set; }
    public DateTime MovedAt { get; private set; }

    private StockMovement() { }

    public StockMovement(Guid id, Guid productId, decimal quantity, StockMovementType movementType,
        string? referenceDocument = null, string? notes = null, string? unitCode = null, decimal? unitQuantity = null)
    {
        if (quantity == 0) throw new ArgumentException("Quantity cannot be zero.", nameof(quantity));

        Id = id;
        ProductId = productId;
        Quantity = quantity;
        MovementType = movementType;
        ReferenceDocument = referenceDocument?.Trim();
        Notes = notes?.Trim();
        UnitCode = unitCode;
        UnitQuantity = unitQuantity;
        MovedAt = DateTime.UtcNow;
    }
}
