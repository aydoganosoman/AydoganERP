using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;

namespace Inventory.Application.Features.SerialInventory.Commands.RegisterSerial;

public record RegisterSerialCommand(Guid ProductId, string SerialNumber, Guid? WarehouseId = null)
    : ICommand<SerialInventoryDto>, IInventoryRequest;
