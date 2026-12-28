using BuildingBlocks.Application.OpenApi;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.VatRates.Dtos;

public sealed record CompanyVatRateDto(
    Guid Id,
    string Code,
    string Name,
    [property: ApiField(Sortable = true)] decimal Rate,
    int? OkcDepartmentNo,
    bool IsDefault,
    [property: ApiField(Filterable = true)] bool IsActive,
    [property: ApiField(Sortable = true)] int SortOrder)
{
    public static CompanyVatRateDto From(CompanyVatRate v) =>
        new(v.Id, v.Code, v.Name, v.Rate, v.OkcDepartmentNo, v.IsDefault, v.IsActive, v.SortOrder);
}
