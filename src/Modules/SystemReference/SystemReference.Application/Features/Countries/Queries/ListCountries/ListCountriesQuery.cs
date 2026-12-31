using BuildingBlocks.Application.Messaging;

namespace SystemReference.Application.Features.Countries.Queries.ListCountries;

public sealed record ListCountriesQuery(string? Query = null, bool? IsActive = null)
    : IQuery<IReadOnlyList<CountryDto>>;
