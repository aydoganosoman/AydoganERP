namespace Orders.Application.Features.Quotes.Dtos;

public sealed record QuoteLineInput(
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string? UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate = 0m,
    decimal VatRate = 20m);
