using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Quotes.Queries.ListQuotes;

public sealed record ListQuotesQuery(
    OrderDirection? Direction = null,
    QuoteStatus? Status = null,
    Guid? CustomerId = null,
    string? Q = null) : IQuery<IReadOnlyList<QuoteDto>>, IOrdersRequest;
