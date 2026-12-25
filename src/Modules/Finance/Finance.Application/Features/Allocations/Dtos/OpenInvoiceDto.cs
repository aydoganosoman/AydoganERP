using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Allocations.Dtos;

public sealed record OpenInvoiceDto(
    Guid Id,
    string? DocumentNumber,
    InvoiceType InvoiceType,
    Guid? CustomerId,
    string? CustomerName,
    DateTime InvoiceDate,
    DateTime? DueDate,
    string Currency,
    decimal PayableTotal,
    decimal PaidAmount,
    decimal RemainingAmount,
    InvoicePaymentStatus PaymentStatus,
    int OverdueDays);
