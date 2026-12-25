using Finance.Domain.Entities;

namespace Finance.Application.Features.Despatches.Common;

public record DespatchLineItem(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    string? UnitCode = null,
    string? ProductCode = null,
    decimal? UnitPrice = null,
    string? Barcode = null,
    Guid? WarehouseId = null)
{
    public DespatchLineData ToDomain() => new(ProductId, Description, Quantity, UnitCode, ProductCode, UnitPrice, Barcode, WarehouseId);
}
