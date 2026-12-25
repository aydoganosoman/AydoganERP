using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.SerialInventory.Queries.ListSerialInventory;

public record ListSerialInventoryQuery(Guid? ProductId = null, SerialStatus? Status = null, Guid? WarehouseId = null)
    : IQuery<IReadOnlyList<SerialInventoryDto>>, IInventoryRequest;
