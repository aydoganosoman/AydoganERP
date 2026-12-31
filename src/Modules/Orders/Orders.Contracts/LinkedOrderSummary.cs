using Orders.Contracts.Enums;

namespace Orders.Contracts;

public sealed record LinkedOrderSummary(
    Guid OrderId,
    string OrderNumber,
    DateTime OrderDate,
    OrderDirection Direction);
