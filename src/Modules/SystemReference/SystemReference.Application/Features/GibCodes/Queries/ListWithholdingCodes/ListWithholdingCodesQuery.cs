using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.GibCodes.Dtos;

namespace SystemReference.Application.Features.GibCodes.Queries.ListWithholdingCodes;

public record ListWithholdingCodesQuery : IQuery<IReadOnlyList<WithholdingCodeDto>>;
