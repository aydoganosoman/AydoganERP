using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockLots.Queries.SuggestLotAllocation;

public record SuggestLotAllocationQuery(
    Guid WarehouseId,
    Guid ProductId,
    decimal Quantity,
    LotAllocationStrategy Strategy = LotAllocationStrategy.Fefo)
    : IQuery<LotAllocationPlan>, IInventoryRequest;
