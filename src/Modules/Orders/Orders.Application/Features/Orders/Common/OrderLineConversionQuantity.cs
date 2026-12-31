namespace Orders.Application.Features.Orders.Common;

public sealed record OrderLineConversionQuantity(Guid OrderLineId, decimal Quantity);
