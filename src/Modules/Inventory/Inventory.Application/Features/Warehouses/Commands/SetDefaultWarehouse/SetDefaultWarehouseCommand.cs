using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;

namespace Inventory.Application.Features.Warehouses.Commands.SetDefaultWarehouse;

public record SetDefaultWarehouseCommand(Guid Id) : ICommand<WarehouseDto>, IInventoryRequest;
