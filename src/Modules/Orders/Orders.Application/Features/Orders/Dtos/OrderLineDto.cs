namespace Orders.Application.Features.Orders.Dtos;

public sealed record OrderLineDto(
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
    decimal LineSubTotal,
    decimal LineDiscountAmount,
    decimal LineVatAmount,
    decimal LineTotal,
    decimal DespatchedQuantity,
    decimal InvoicedQuantity,
    decimal RemainingDespatchQuantity,
    decimal RemainingInvoiceQuantity);
