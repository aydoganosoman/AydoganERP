using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Dtos;

public record StockVoucherDto(
    Guid Id,
    string VoucherNumber,
    StockVoucherType VoucherType,
    StockVoucherStatus Status,
    Guid WarehouseId,
    Guid? TargetWarehouseId,
    bool AutoReceive,
    DateTime VoucherDate,
    string? ReasonCode,
    string? ReferenceDocument,
    string? Notes,
    DateTime? DispatchedAt,
    DateTime? PostedAt,
    DateTime? CancelledAt,
    string? CancellationReason,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<StockVoucherLineDto> Lines,
    IReadOnlyList<string>? Warnings = null,
    Guid? BranchId = null,
    Guid? TargetBranchId = null)
{
    public static StockVoucherDto From(StockVoucher v, IReadOnlyList<string>? warnings = null) =>
        new(
            v.Id,
            v.VoucherNumber,
            v.VoucherType,
            v.Status,
            v.WarehouseId,
            v.TargetWarehouseId,
            v.AutoReceive,
            v.VoucherDate,
            v.ReasonCode,
            v.ReferenceDocument,
            v.Notes,
            v.DispatchedAt,
            v.PostedAt,
            v.CancelledAt,
            v.CancellationReason,
            v.CreatedAt,
            v.UpdatedAt,
            v.Lines.OrderBy(l => l.LineNumber)
                .Select(l => new StockVoucherLineDto(
                    l.Id, l.LineNumber, l.ProductId, l.UnitCode, l.Quantity, l.ReceivedQuantity, l.UnitCost, l.Notes,
                    l.LocationId, l.TargetLocationId, l.LotNumber, l.ExpiryDate, l.SerialNumbers))
                .ToList(),
            warnings,
            v.BranchId,
            v.TargetBranchId);
}
