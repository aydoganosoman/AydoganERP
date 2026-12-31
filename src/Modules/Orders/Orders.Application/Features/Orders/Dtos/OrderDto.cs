using BuildingBlocks.Application.OpenApi;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Dtos;

public sealed record OrderDto(
    Guid Id,
    Guid BranchId,
    [property: ApiField(Sortable = true, Filterable = true)] string DocumentNumber,
    [property: ApiField(Filterable = true)] OrderDirection Direction,
    [property: ApiField(Filterable = true)] OrderStatus Status,
    [property: ApiField(Sortable = true)] DateTime OrderDate,
    DateTime? ExpectedDeliveryDate,
    Guid? SourceQuoteId,
    [property: ApiField(Filterable = true)] Guid? CustomerId,
    string? ProspectName,
    string Currency,
    decimal ExchangeRate,
    Guid? WarehouseId,
    bool ReserveStockOnApproval,
    bool IsStockReserved,
    [property: ApiField(Filterable = true)] OrderSourceChannel SourceChannel,
    string? ExternalOrderId,
    string? ExternalOrderNumber,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal VatTotal,
    [property: ApiField(Sortable = true)] decimal GrandTotal,
    Guid? ApprovalRequestId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
