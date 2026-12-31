using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Queries.ListOrders;

public sealed record ListOrdersQuery(
    OrderDirection? Direction = null,
    OrderStatus? Status = null,
    Guid? CustomerId = null,
    OrderSourceChannel? SourceChannel = null,
    string? Q = null) : IQuery<IReadOnlyList<OrderDto>>, IOrdersRequest;
