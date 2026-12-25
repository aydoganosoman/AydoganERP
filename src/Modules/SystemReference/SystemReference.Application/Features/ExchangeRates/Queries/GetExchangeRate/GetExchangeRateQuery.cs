using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.ExchangeRates.Dtos;

namespace SystemReference.Application.Features.ExchangeRates.Queries.GetExchangeRate;

public sealed record GetExchangeRateQuery(
    string CurrencyCode,
    DateOnly? AsOf = null) : IQuery<ExchangeRateDto?>;
