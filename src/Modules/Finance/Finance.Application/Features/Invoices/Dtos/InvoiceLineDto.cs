using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Dtos;

public record InvoiceLineDto(
    Guid Id,
    int LineNumber,
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    decimal VatRate,
    string? VatExemptionCode,
    string? VatExemptionReason,
    string? WithholdingCode,
    decimal? WithholdingRate,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    decimal VatAmount,
    decimal WithholdingAmount,
    decimal LineTotal,
    decimal InvoiceDiscountShare,
    string? Note,
    string? CustomsCode,
    string? Barcode,
    IReadOnlyList<LineDiscountDto> Discounts,
    Guid? WarehouseId = null)
{
    public static InvoiceLineDto From(InvoiceLine line) =>
        new(line.Id, line.LineNumber, line.ProductId, line.ProductCode, line.Description, line.UnitCode, line.Quantity,
            line.UnitPrice, line.DiscountRate, line.VatRate, line.VatExemptionCode, line.VatExemptionReason,
            line.WithholdingCode, line.WithholdingRate, line.GrossAmount, line.DiscountAmount, line.NetAmount,
            line.VatAmount, line.WithholdingAmount, line.LineTotal, line.InvoiceDiscountShare, line.Note,
            line.CustomsCode, line.Barcode,
            line.Discounts.Select(d => new LineDiscountDto(d.Type, d.Value)).ToList(), line.WarehouseId);
}
