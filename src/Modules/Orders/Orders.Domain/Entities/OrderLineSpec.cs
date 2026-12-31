namespace Orders.Domain.Entities;

public sealed record OrderLineSpec(
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string? UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    decimal VatRate);
