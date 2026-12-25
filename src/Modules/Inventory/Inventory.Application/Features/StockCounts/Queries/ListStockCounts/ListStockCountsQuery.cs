using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockCounts.Queries.ListStockCounts;

public record ListStockCountsQuery(
    Guid? WarehouseId = null,
    StockCountStatus? Status = null,
    DateTime? From = null,
    DateTime? To = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 50)
    : IQuery<PagedResult<StockCountListItemDto>>, IInventoryRequest;
