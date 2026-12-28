using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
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
    DateTime UpdatedAt,
    [property: ApiField(Filterable = true)] Guid? BranchId = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchCode = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchName = null,
    Guid? CityId = null,
    Guid? DistrictId = null,
    decimal? Latitude = null,
    decimal? Longitude = null)
{
    public static WarehouseDto From(Warehouse w, string? branchCode = null, string? branchName = null) =>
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
            w.UpdatedAt,
            w.BranchId,
            branchCode,
            branchName,
            w.CityId,
            w.DistrictId,
            w.Latitude,
            w.Longitude);
}
