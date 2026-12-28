using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.WarehouseLocations.Dtos;

public record WarehouseLocationDto(
    Guid Id,
    Guid WarehouseId,
    Guid? ParentLocationId,
    string Code,
    string Name,
    LocationType Type,
    string? Barcode,
    bool IsPickable,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    decimal? Latitude = null,
    decimal? Longitude = null)
{
    public static WarehouseLocationDto From(WarehouseLocation l) =>
        new(l.Id, l.WarehouseId, l.ParentLocationId, l.Code, l.Name, l.Type,
            l.Barcode, l.IsPickable, l.IsActive, l.CreatedAt, l.UpdatedAt, l.Latitude, l.Longitude);
}
