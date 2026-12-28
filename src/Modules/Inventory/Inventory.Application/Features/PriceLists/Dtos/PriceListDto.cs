using BuildingBlocks.Application.OpenApi;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.PriceLists.Dtos;

public sealed record PriceListDto(
    Guid Id,
    [property: ApiField(Sortable = true, Filterable = true)] string Code,
    [property: ApiField(Sortable = true, Filterable = true)] string Name,
    [property: ApiField(Filterable = true)] PriceDirection Direction,
    [property: ApiField(Filterable = true)] string Currency,
    bool PriceIncludesVat,
    [property: ApiField(Filterable = true)] bool IsDefault,
    [property: ApiField(Filterable = true)] bool IsActive,
    [property: ApiField(Sortable = true)] int SortOrder,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static PriceListDto From(PriceList p) =>
        new(
            p.Id,
            p.Code,
            p.Name,
            p.Direction,
            p.Currency,
            p.PriceIncludesVat,
            p.IsDefault,
            p.IsActive,
            p.SortOrder,
            p.CreatedAtUtc,
            p.UpdatedAtUtc);
}
