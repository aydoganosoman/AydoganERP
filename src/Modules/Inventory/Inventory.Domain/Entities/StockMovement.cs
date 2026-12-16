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
    public int Quantity { get; private set; }
    public StockMovementType MovementType { get; private set; }
    public string? ReferenceDocument { get; private set; }
    public string? Notes { get; private set; }
    public DateTime MovedAt { get; private set; }

    private StockMovement() { }

    public StockMovement(Guid id, Guid productId, int quantity, StockMovementType movementType,
        string? referenceDocument = null, string? notes = null)
    {
        if (quantity == 0) throw new ArgumentException("Quantity cannot be zero.", nameof(quantity));

        Id = id;
        ProductId = productId;
        Quantity = quantity;
        MovementType = movementType;
        ReferenceDocument = referenceDocument?.Trim();
        Notes = notes?.Trim();
        MovedAt = DateTime.UtcNow;
    }
}
