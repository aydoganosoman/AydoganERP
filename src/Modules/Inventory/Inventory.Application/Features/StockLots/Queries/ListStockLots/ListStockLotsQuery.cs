using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockLots.Dtos;

namespace Inventory.Application.Features.StockLots.Queries.ListStockLots;

public record ListStockLotsQuery(
    Guid? WarehouseId = null,
    Guid? ProductId = null,
    Guid? LocationId = null,
    bool? NonZeroOnly = null,
    int? ExpiringWithinDays = null,
    bool IncludeExpired = true,
    string? Q = null,
    int Page = 1,
    int PageSize = 50)
    : IQuery<PagedResult<StockLotDto>>, IInventoryRequest;
