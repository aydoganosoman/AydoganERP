namespace Inventory.Domain.Enums;

public enum StockMovementType
{
    Purchase = 0,
    Sale = 1,
    ReturnFromCustomer = 2,
    ReturnToSupplier = 3,
    Adjustment = 4,
    Transfer = 5,
    /// <summary>The stock a card was opened with, or what a card held before its movements were recorded.</summary>
    Opening = 6
}
