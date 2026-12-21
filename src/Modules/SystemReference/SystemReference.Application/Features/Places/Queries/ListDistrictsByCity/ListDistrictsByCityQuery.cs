using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.Places.Dtos;

namespace SystemReference.Application.Features.Places.Queries.ListDistrictsByCity;

public record ListDistrictsByCityQuery(Guid CityId) : IQuery<IReadOnlyList<DistrictDto>>;
