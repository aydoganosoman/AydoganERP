using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;

namespace Orders.Application.Features.Quotes.Commands.CancelQuote;

public sealed record CancelQuoteCommand(Guid Id, string? Reason = null)
    : ICommand<QuoteDetailDto>, IOrdersRequest;
