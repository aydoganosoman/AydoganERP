using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.GibCodes.Dtos;

namespace SystemReference.Application.Features.GibCodes.Queries.ListVatExemptionCodes;

public record ListVatExemptionCodesQuery(string? Kind = null) : IQuery<IReadOnlyList<VatExemptionCodeDto>>;
