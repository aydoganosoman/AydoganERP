using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Common;

namespace Orders.Application.Features.Orders.Commands.ConvertOrdersToInvoice;

public sealed record ConvertOrdersToInvoiceCommand(
    IReadOnlyList<Guid> OrderIds,
    DateTime? InvoiceDate = null,
    IReadOnlyList<OrderLineConversionQuantity>? LineQuantities = null,
    string? Notes = null) : ICommand<ConvertOrdersToInvoiceResult>, IOrdersRequest;
