using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Dtos;

public record StockVoucherListItemDto(
    Guid Id,
    string VoucherNumber,
    StockVoucherType VoucherType,
    StockVoucherStatus Status,
    Guid WarehouseId,
    Guid? TargetWarehouseId,
    bool AutoReceive,
    DateTime VoucherDate,
    string? ReasonCode,
    string? ReferenceDocument,
    int LineCount,
    DateTime? DispatchedAt,
    DateTime? PostedAt,
    DateTime? CancelledAt,
    [property: ApiField(Filterable = true)] Guid? BranchId = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchCode = null,
    [property: ApiField(SourceModule = "TenantManagement", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] string? BranchName = null,
    Guid? TargetBranchId = null);
