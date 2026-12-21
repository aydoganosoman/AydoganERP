using BuildingBlocks.Application.Messaging;
using SystemReference.Application.Features.TaxOffices.Dtos;

namespace SystemReference.Application.Features.TaxOffices.Queries.SearchTaxOffices;

public record SearchTaxOfficesQuery(string? Query = null, string? CityPlateCode = null, Guid? CityId = null)
    : IQuery<IReadOnlyList<TaxOfficeDto>>;
