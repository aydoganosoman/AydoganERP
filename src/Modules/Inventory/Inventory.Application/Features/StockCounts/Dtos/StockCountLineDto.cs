namespace Inventory.Application.Features.StockCounts.Dtos;

public record StockCountLineDto(
    Guid Id,
    int LineNumber,
    Guid ProductId,
    decimal SystemQuantity,
    decimal? CountedQuantity,
    decimal? VarianceQuantity,
    decimal UnitCost,
    string? Notes);
