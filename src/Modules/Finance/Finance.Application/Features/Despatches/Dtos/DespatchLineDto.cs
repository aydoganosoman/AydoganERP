namespace Finance.Application.Features.Despatches.Dtos;

public record DespatchLineDto(
    Guid Id,
    int LineNumber,
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? Amount,
    string? Barcode = null,
    Guid? WarehouseId = null);
