using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.WarehouseLocations.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.WarehouseLocations.Commands.UpdateWarehouseLocation;

public record UpdateWarehouseLocationCommand(
    Guid WarehouseId,
    Guid LocationId,
    string Name,
    LocationType Type = LocationType.Standard,
    Guid? ParentLocationId = null,
    string? Barcode = null,
    bool IsPickable = true)
    : ICommand<WarehouseLocationDto>, IInventoryRequest;
