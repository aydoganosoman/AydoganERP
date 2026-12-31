using Orders.Contracts.Enums;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Quotes.Dtos;

public sealed record QuoteDetailDto(
    Guid Id,
    Guid BranchId,
    string DocumentNumber,
    OrderDirection Direction,
    QuoteStatus Status,
    int RevisionNo,
    DateTime QuoteDate,
    DateTime? ValidUntil,
    Guid? CustomerId,
    string? ProspectName,
    string? ProspectTaxNumber,
    string? ProspectPhone,
    string? ProspectEmail,
    string? ProspectAddress,
    string Currency,
    decimal ExchangeRate,
    string? Notes,
    decimal SubTotal,
    decimal DiscountTotal,
    decimal VatTotal,
    decimal GrandTotal,
    Guid? ApprovalRequestId,
    DateTime? ApprovedAtUtc,
    Guid? ApprovedByUserId,
    string? RejectionReason,
    Guid? ConvertedOrderId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<QuoteLineDto> Lines);
