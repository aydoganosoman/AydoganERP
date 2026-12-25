using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockCounts.Dtos;

public record StockCountListItemDto(
    Guid Id,
    string CountNumber,
    Guid WarehouseId,
    StockCountStatus Status,
    DateTime CountDate,
    int LineCount,
    int CountedLineCount,
    Guid? AdjustmentVoucherId,
    DateTime? PostedAt,
    DateTime? CancelledAt);
