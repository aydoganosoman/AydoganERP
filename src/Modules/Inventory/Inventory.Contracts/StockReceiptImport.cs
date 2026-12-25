namespace Inventory.Contracts;

public record IncomingDespatchReceiptLine(
    Guid ProductId,
    decimal Quantity,
    string? UnitCode = null,
    Guid? LocationId = null,
    string? LotNumber = null,
    DateOnly? ExpiryDate = null,
    IReadOnlyList<string>? SerialNumbers = null,
    string? Notes = null);

public record IncomingDespatchReceiptRequest(
    Guid DespatchId,
    string DocumentNumber,
    DateTime ReceiptDate,
    Guid WarehouseId,
    IReadOnlyList<IncomingDespatchReceiptLine> Lines,
    bool AutoPost = true,
    string? Notes = null);

public record IncomingDespatchReceiptResult(
    Guid VoucherId,
    string VoucherNumber,
    bool Posted,
    IReadOnlyList<string> Warnings);

/// <summary>Creates (and optionally posts) a warehouse receipt voucher from a received e-despatch.</summary>
public interface IStockReceiptImporter
{
    Task<IncomingDespatchReceiptResult> ImportAsync(
        IncomingDespatchReceiptRequest request,
        CancellationToken cancellationToken = default);
}
