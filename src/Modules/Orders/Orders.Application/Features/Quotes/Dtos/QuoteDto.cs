using BuildingBlocks.Application.OpenApi;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Quotes.Dtos;

public sealed record QuoteDto(
    Guid Id,
    Guid BranchId,
    [property: ApiField(Sortable = true, Filterable = true)] string DocumentNumber,
    [property: ApiField(Filterable = true)] OrderDirection Direction,
    [property: ApiField(Filterable = true)] QuoteStatus Status,
    int RevisionNo,
    [property: ApiField(Sortable = true)] DateTime QuoteDate,
    DateTime? ValidUntil,
    [property: ApiField(Filterable = true)] Guid? CustomerId,
    string? ProspectName,
    string Currency,
    decimal ExchangeRate,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal VatTotal,
    [property: ApiField(Sortable = true)] decimal GrandTotal,
    Guid? ApprovalRequestId,
    Guid? ConvertedOrderId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);
