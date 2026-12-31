using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;

namespace Orders.Application.Features.Quotes.Commands.SubmitQuoteForApproval;

public sealed record SubmitQuoteForApprovalCommand(Guid Id, string? Summary = null)
    : ICommand<QuoteDetailDto>, IOrdersRequest;
