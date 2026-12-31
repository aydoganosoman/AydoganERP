using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;

namespace Orders.Application.Features.Orders.Commands.SubmitOrderForApproval;

public sealed record SubmitOrderForApprovalCommand(Guid Id, string? Summary = null)
    : ICommand<OrderDetailDto>, IOrdersRequest;
