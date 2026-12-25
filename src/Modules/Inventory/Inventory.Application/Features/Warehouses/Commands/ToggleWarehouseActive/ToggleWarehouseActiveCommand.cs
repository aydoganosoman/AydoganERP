using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;

namespace Inventory.Application.Features.Warehouses.Commands.ToggleWarehouseActive;

public record ToggleWarehouseActiveCommand(Guid Id, bool IsActive) : ICommand<WarehouseDto>, IInventoryRequest;
