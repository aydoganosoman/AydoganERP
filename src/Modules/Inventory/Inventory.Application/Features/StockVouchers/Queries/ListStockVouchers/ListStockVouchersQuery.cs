using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Queries.ListStockVouchers;

public record ListStockVouchersQuery(
    StockVoucherType? VoucherType = null,
    StockVoucherStatus? Status = null,
    Guid? WarehouseId = null,
    DateTime? From = null,
    DateTime? To = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 50,
    Guid? BranchId = null)
    : IQuery<PagedResult<StockVoucherListItemDto>>, IInventoryRequest;
