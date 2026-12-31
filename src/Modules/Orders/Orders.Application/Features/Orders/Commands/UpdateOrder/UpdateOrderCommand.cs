using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Orders.Commands.UpdateOrder;

public sealed record UpdateOrderCommand(
    Guid Id,
    DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    Guid? CustomerId,
    string? ProspectName,
    string? ProspectTaxNumber,
    string? ProspectPhone,
    string? ProspectEmail,
    string? ProspectAddress,
    string Currency,
    decimal ExchangeRate,
    Guid? WarehouseId,
    bool ReserveStockOnApproval,
    string? ExternalOrderId,
    string? ExternalOrderNumber,
    Guid? IntegrationConnectionId,
    string? CargoCompany,
    string? CargoTrackingNumber,
    string? ShippingAddress,
    string? Notes,
    IReadOnlyList<OrderLineInput> Lines) : ICommand<OrderDetailDto>, IOrdersRequest;
