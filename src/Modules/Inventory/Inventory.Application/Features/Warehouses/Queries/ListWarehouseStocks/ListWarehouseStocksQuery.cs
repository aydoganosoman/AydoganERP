using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;

namespace Inventory.Application.Features.Warehouses.Queries.ListWarehouseStocks;

public record ListWarehouseStocksQuery(
    Guid? WarehouseId = null,
    Guid? ProductId = null,
    bool? LowStockOnly = null,
    bool? NonZeroOnly = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 50)
    : IQuery<PagedResult<WarehouseStockDto>>, IInventoryRequest;
