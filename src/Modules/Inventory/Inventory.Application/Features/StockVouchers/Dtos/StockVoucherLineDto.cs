namespace Inventory.Application.Features.StockVouchers.Dtos;

public record StockVoucherLineDto(
    Guid Id,
    int LineNumber,
    Guid ProductId,
    string? UnitCode,
    decimal Quantity,
    decimal? ReceivedQuantity,
    decimal? UnitCost,
    string? Notes,
    Guid? LocationId = null,
    Guid? TargetLocationId = null,
    string? LotNumber = null,
    DateOnly? ExpiryDate = null,
    IReadOnlyList<string>? SerialNumbers = null);
