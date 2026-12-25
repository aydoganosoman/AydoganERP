using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.ExchangeRates.Dtos;

namespace SystemReference.Application.Features.ExchangeRates.Queries.ListExchangeRates;

public sealed record ListExchangeRatesQuery(
    DateOnly? Date = null,
    string? CurrencyCode = null) : IQuery<IReadOnlyList<ExchangeRateDto>>;
