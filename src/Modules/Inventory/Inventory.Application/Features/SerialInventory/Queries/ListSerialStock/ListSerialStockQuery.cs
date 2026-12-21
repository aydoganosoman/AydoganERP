using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.SerialInventory.Dtos;

namespace Inventory.Application.Features.SerialInventory.Queries.ListSerialStock;

public record ListSerialStockQuery(Guid? ProductId = null)
    : IQuery<IReadOnlyList<SerialStockDto>>, IInventoryRequest;
