using BuildingBlocks.Application.OpenApi;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Brands.Dtos;

public sealed record BrandDto(
    Guid Id,
    [property: ApiField(Sortable = true, Filterable = true)] string Name,
    [property: ApiField(Filterable = true)] string? Code,
    [property: ApiField(Filterable = true)] bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static BrandDto From(Brand b) =>
        new(b.Id, b.Name, b.Code, b.IsActive, b.CreatedAtUtc, b.UpdatedAtUtc);
}
