using BuildingBlocks.Application.OpenApi;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CommercialReceipts.Dtos;

public sealed record CommercialReceiptSummaryDto(
    Guid Id,
    [property: ApiField(Sortable = true, Filterable = true)] string? ReceiptNumber,
    [property: ApiField(Filterable = true)] CommercialReceiptType ReceiptType,
    [property: ApiField(Filterable = true)] CommercialReceiptChannel Channel,
    [property: ApiField(Filterable = true)] CommercialReceiptStatus Status,
    PriceMode PriceMode,
    [property: ApiField(Sortable = true, Filterable = true)] DateTime ReceiptDate,
    [property: ApiField(Filterable = true)] Guid? CustomerId,
    [property: ApiField(Filterable = true)] string? CustomerName,
    [property: ApiField(Filterable = true)] Guid? WarehouseId,
    [property: ApiField(Filterable = true)] string Currency,
    [property: ApiField(Sortable = true)] decimal PayableTotal,
    decimal PaidAmount,
    decimal RemainingAmount,
    [property: ApiField(Filterable = true)] InvoicePaymentStatus PaymentStatus,
    [property: ApiField(Filterable = true)] Guid? ConvertedInvoiceId,
    [property: ApiField(Filterable = true)] Guid? CategoryId,
    [property: ApiField(Filterable = true)] Guid? FolderId,
    IReadOnlyList<Guid> TagIds,
    DateTime CreatedAtUtc)
{
    public static CommercialReceiptSummaryDto From(CommercialReceipt r) => new(
        r.Id,
        r.ReceiptNumber,
        r.ReceiptType,
        r.Channel,
        r.Status,
        r.PriceMode,
        r.ReceiptDate,
        r.CustomerId,
        r.CustomerName,
        r.WarehouseId,
        r.Currency,
        r.PayableTotal,
        r.PaidAmount,
        r.RemainingAmount,
        r.PaymentStatus,
        r.ConvertedInvoiceId,
        r.CategoryId,
        r.FolderId,
        r.TagIds.ToList(),
        r.CreatedAtUtc);
}
