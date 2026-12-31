using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Orders.Commands.ReleaseOrderStock;

public sealed record ReleaseOrderStockCommand(Guid Id, string? Notes = null)
    : ICommand<OrderDetailDto>, IOrdersRequest;
