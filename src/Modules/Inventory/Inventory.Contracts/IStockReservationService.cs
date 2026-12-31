namespace Inventory.Contracts;

/// <summary>Manages warehouse stock reservations linked to external module documents (e.g. SalesOrder).</summary>
public interface IStockReservationService
{
    Task ReserveForReferenceAsync(
        string referenceType,
        Guid referenceId,
        string referenceNumber,
        Guid warehouseId,
        IReadOnlyList<StockReservationLineInput> items,
        DateTime? expiresAtUtc = null,
        string? notes = null,
        CancellationToken ct = default);

    Task ConsumeForReferenceAsync(
        string referenceType,
        Guid referenceId,
        IReadOnlyList<StockReservationLineInput>? items = null,
        CancellationToken ct = default);

    Task ReleaseForReferenceAsync(
        string referenceType,
        Guid referenceId,
        string? notes = null,
        CancellationToken ct = default);
}
