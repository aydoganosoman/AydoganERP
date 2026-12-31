namespace Inventory.Contracts;

/// <summary>Represents a catalog product quantity for stock reservation operations.</summary>
public sealed record StockReservationLineInput(Guid ProductId, decimal Quantity);
