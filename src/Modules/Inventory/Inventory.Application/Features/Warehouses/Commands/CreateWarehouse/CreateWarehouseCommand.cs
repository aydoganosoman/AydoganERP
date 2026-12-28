using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Warehouses.Commands.CreateWarehouse;

public record CreateWarehouseCommand(
    string Code,
    string Name,
    WarehouseType Type = WarehouseType.Standard,
    string? Description = null,
    string? City = null,
    string? District = null,
    string? AddressLine = null,
    string? PostalCode = null,
    string? ManagerName = null,
    string? Phone = null,
    bool IsDefault = false,
    bool UseLocations = false,
    bool? AllowNegativeStock = null,
    Guid? BranchId = null,
    Guid? CityId = null,
    Guid? DistrictId = null,
    decimal? Latitude = null,
    decimal? Longitude = null)
    : ICommand<WarehouseDto>, IInventoryRequest
{
    public WarehouseData ToData() =>
        new(Name, Type, Description, City, District, AddressLine, PostalCode, ManagerName, Phone,
            UseLocations, AllowNegativeStock, CityId, DistrictId, Latitude, Longitude);
}
