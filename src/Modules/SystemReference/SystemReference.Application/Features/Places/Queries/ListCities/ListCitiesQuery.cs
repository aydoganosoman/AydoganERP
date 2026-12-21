using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.Places.Dtos;

namespace SystemReference.Application.Features.Places.Queries.ListCities;

public record ListCitiesQuery : IQuery<IReadOnlyList<CityDto>>;
