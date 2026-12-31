using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Commands.CreateOrder;

public sealed record CreateOrderCommand(
    string DocumentNumber,
    OrderDirection Direction,
    DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    Guid? SourceQuoteId,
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
    OrderSourceChannel SourceChannel,
    string? ExternalOrderId,
    string? ExternalOrderNumber,
    Guid? IntegrationConnectionId,
    string? CargoCompany,
    string? CargoTrackingNumber,
    string? ShippingAddress,
    string? Notes,
    IReadOnlyList<OrderLineInput> Lines) : ICommand<OrderDetailDto>, IOrdersRequest;
