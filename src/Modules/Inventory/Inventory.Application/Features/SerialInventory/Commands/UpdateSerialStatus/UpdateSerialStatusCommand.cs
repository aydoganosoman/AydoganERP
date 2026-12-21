using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.SerialInventory.Commands.UpdateSerialStatus;

public record UpdateSerialStatusCommand(Guid Id, SerialStatus Status)
    : ICommand<SerialInventoryDto>, IInventoryRequest;
