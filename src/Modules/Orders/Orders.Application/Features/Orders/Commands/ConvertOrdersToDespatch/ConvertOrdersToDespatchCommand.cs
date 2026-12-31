using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Common;

namespace Orders.Application.Features.Orders.Commands.ConvertOrdersToDespatch;

public sealed record ConvertOrdersToDespatchCommand(
    IReadOnlyList<Guid> OrderIds,
    DateTime? DespatchDate = null,
    IReadOnlyList<OrderLineConversionQuantity>? LineQuantities = null,
    string? Notes = null) : ICommand<ConvertOrdersToDespatchResult>, IOrdersRequest;
