using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.CommercialReceipts.Dtos;

public sealed record CommercialReceiptLineDto(
    Guid Id,
    int LineNumber,
    Guid? ProductId,
    Guid? WarehouseId,
    string? ProductCode,
    string? Barcode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    IReadOnlyList<LineDiscountDto> Discounts,
    decimal VatRate,
    string? Note,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal ReceiptDiscountShare,
    decimal NetAmount,
    decimal VatAmount,
    decimal LineTotal)
{
    public static CommercialReceiptLineDto From(CommercialReceiptLine l) => new(
        l.Id,
        l.LineNumber,
        l.ProductId,
        l.WarehouseId,
        l.ProductCode,
        l.Barcode,
        l.Description,
        l.UnitCode,
        l.Quantity,
        l.UnitPrice,
        l.DiscountRate,
        l.Discounts.Select(d => new LineDiscountDto(d.Type, d.Value)).ToList(),
        l.VatRate,
        l.Note,
        l.GrossAmount,
        l.DiscountAmount,
        l.ReceiptDiscountShare,
        l.NetAmount,
        l.VatAmount,
        l.LineTotal);
}
