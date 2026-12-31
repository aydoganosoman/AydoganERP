using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Orders.Commands.CancelOrder;

public sealed record CancelOrderCommand(Guid Id, string? Reason = null)
    : ICommand<OrderDetailDto>, IOrdersRequest;
