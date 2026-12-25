using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.WarehouseLocations.Dtos;

namespace Inventory.Application.Features.WarehouseLocations.Commands.ToggleWarehouseLocationActive;

public record ToggleWarehouseLocationActiveCommand(Guid WarehouseId, Guid LocationId, bool IsActive)
    : ICommand<WarehouseLocationDto>, IInventoryRequest;
