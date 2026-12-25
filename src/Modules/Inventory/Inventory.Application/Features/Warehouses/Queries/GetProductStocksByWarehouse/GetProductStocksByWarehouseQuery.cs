using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;

namespace Inventory.Application.Features.Warehouses.Queries.GetProductStocksByWarehouse;

public record GetProductStocksByWarehouseQuery(Guid ProductId)
    : IQuery<IReadOnlyList<ProductWarehouseStockDto>>, IInventoryRequest;
