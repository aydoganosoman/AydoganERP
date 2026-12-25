using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Common;

public record InvoiceLineItem(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate,
    string? ProductCode = null,
    string? UnitCode = null,
    decimal DiscountRate = 0,
    string? VatExemptionCode = null,
    string? VatExemptionReason = null,
    string? WithholdingCode = null,
    decimal? WithholdingRate = null,
    string? Note = null,
    string? CustomsCode = null,
    string? Barcode = null,
    IReadOnlyList<LineDiscountDto>? Discounts = null,
    Guid? WarehouseId = null)
{
    public InvoiceLineData ToDomain() =>
        new(ProductId, Description, Quantity, UnitPrice, VatRate, ProductCode, UnitCode, DiscountRate,
            VatExemptionCode, VatExemptionReason, WithholdingCode, WithholdingRate, Note, CustomsCode,
            Barcode, Discounts?.Select(d => new LineDiscount(d.Type, d.Value)).ToList(), WarehouseId);
}
