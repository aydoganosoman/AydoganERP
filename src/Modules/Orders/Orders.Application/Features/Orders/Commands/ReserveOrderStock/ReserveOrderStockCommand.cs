using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Orders.Commands.ReserveOrderStock;

public sealed record ReserveOrderStockCommand(
    Guid Id,
    Guid? WarehouseId = null,
    DateTime? ExpiresAtUtc = null,
    string? Notes = null) : ICommand<OrderDetailDto>, IOrdersRequest;
