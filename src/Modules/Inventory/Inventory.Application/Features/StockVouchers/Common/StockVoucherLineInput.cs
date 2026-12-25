using Inventory.Domain.Entities;

namespace Inventory.Application.Features.StockVouchers.Common;

public record StockVoucherLineInput(
    Guid ProductId,
    decimal Quantity,
    string? UnitCode = null,
    decimal? UnitCost = null,
    string? Notes = null,
    Guid? LocationId = null,
    Guid? TargetLocationId = null,
    string? LotNumber = null,
    DateOnly? ExpiryDate = null,
    IReadOnlyList<string>? SerialNumbers = null)
{
    public StockVoucherLineData ToDomain() =>
        new(ProductId, Quantity, UnitCode, UnitCost, Notes, LocationId, TargetLocationId, LotNumber, ExpiryDate, SerialNumbers);
}
