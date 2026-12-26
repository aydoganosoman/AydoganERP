using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.CommercialReceipts.Common;

public sealed record CommercialReceiptLineItem(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate,
    string? ProductCode = null,
    string? UnitCode = null,
    decimal DiscountRate = 0,
    IReadOnlyList<LineDiscountDto>? Discounts = null,
    string? Barcode = null,
    string? Note = null,
    Guid? WarehouseId = null)
{
    public CommercialReceiptLineData ToDomain() =>
        new(
            ProductId,
            Description,
            Quantity,
            UnitPrice,
            VatRate,
            ProductCode,
            UnitCode,
            DiscountRate,
            Discounts?.Select(d => new LineDiscount(d.Type, d.Value)).ToList(),
            Barcode,
            Note,
            WarehouseId);
}
