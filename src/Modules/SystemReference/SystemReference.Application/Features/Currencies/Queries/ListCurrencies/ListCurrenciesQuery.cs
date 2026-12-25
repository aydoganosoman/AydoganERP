using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.Currencies.Dtos;

namespace SystemReference.Application.Features.Currencies.Queries.ListCurrencies;

public record ListCurrenciesQuery() : IQuery<IReadOnlyList<CurrencyDto>>;
