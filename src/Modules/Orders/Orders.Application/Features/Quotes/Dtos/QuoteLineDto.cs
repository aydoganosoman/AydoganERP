namespace Orders.Application.Features.Quotes.Dtos;

public sealed record QuoteLineDto(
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
    decimal LineTotal);
