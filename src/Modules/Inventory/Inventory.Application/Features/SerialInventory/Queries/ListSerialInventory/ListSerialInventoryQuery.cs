using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.SerialInventory.Queries.ListSerialInventory;

public record ListSerialInventoryQuery(Guid? ProductId = null, SerialStatus? Status = null)
    : IQuery<IReadOnlyList<SerialInventoryDto>>, IInventoryRequest;
