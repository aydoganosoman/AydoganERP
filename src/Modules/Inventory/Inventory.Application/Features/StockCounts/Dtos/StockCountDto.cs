using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockCounts.Dtos;

public record StockCountDto(
    Guid Id,
    string CountNumber,
    Guid WarehouseId,
    StockCountStatus Status,
    DateTime CountDate,
    string? Notes,
    Guid? AdjustmentVoucherId,
    DateTime? StartedAt,
    DateTime? PostedAt,
    DateTime? CancelledAt,
    string? CancellationReason,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<StockCountLineDto> Lines)
{
    public static StockCountDto From(StockCount c) =>
        new(
            c.Id, c.CountNumber, c.WarehouseId, c.Status, c.CountDate, c.Notes, c.AdjustmentVoucherId,
            c.StartedAt, c.PostedAt, c.CancelledAt, c.CancellationReason, c.CreatedAt, c.UpdatedAt,
            c.Lines.OrderBy(l => l.LineNumber)
                .Select(l => new StockCountLineDto(l.Id, l.LineNumber, l.ProductId, l.SystemQuantity,
                    l.CountedQuantity, l.VarianceQuantity, l.UnitCost, l.Notes))
                .ToList());
}
