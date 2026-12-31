using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Quotes.Commands.ConvertQuoteToOrder;

public sealed record ConvertQuoteToOrderCommand(
    Guid QuoteId,
    string? OrderDocumentNumber = null,
    DateTime? OrderDate = null,
    DateTime? ExpectedDeliveryDate = null,
    Guid? WarehouseId = null,
    bool ReserveStockOnApproval = false) : ICommand<OrderDetailDto>, IOrdersRequest;
