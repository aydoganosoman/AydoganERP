namespace Orders.Application.Features.Orders.Dtos;

public sealed record OrderLineInput(
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string? UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate = 0m,
    decimal VatRate = 20m);
