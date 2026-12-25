using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Warehouses.Dtos;

public record WarehouseDto(
    Guid Id,
    string Code,
    string Name,
    WarehouseType Type,
    string? Description,
    string? City,
    string? District,
    string? AddressLine,
    string? PostalCode,
    string? ManagerName,
    string? Phone,
    bool IsDefault,
    bool UseLocations,
    bool? AllowNegativeStock,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    public static WarehouseDto From(Warehouse w) =>
        new(
            w.Id,
            w.Code,
            w.Name,
            w.Type,
            w.Description,
            w.City,
            w.District,
            w.AddressLine,
            w.PostalCode,
            w.ManagerName,
            w.Phone,
            w.IsDefault,
            w.UseLocations,
            w.AllowNegativeStock,
            w.IsActive,
            w.CreatedAt,
            w.UpdatedAt);
}
