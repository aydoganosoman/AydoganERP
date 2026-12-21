using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.GibCodes.Dtos;

namespace SystemReference.Application.Features.GibCodes.Queries.ListUnitCodes;

public record ListUnitCodesQuery : IQuery<IReadOnlyList<UnitCodeDto>>;
