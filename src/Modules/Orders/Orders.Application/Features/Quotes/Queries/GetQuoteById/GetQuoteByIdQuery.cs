using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;

namespace Orders.Application.Features.Quotes.Queries.GetQuoteById;

public sealed record GetQuoteByIdQuery(Guid Id) : IQuery<QuoteDetailDto>, IOrdersRequest;
