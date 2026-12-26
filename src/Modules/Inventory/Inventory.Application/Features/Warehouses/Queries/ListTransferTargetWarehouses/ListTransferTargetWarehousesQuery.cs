using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;

namespace Inventory.Application.Features.Warehouses.Queries.ListTransferTargetWarehouses;

public sealed record ListTransferTargetWarehousesQuery(string? Q = null)
    : IQuery<IReadOnlyList<TransferTargetWarehouseDto>>, IInventoryRequest;
