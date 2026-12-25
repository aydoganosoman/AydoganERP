using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.TenantBilling.Dtos;

public record TenantBillingRecordDto(
    Guid Id,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    decimal TotalAmount,
    string Currency,
    BillingPaymentStatus PaymentStatus,
    BillingPaymentMethod PaymentMethod,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes,
    DateTime CreatedAt)
{
    public static TenantBillingRecordDto From(TenantBillingRecord r) => new(
        r.Id, r.PeriodStart, r.PeriodEnd, r.Amount, r.VatRate, r.TotalAmount, r.Currency,
        r.PaymentStatus, r.PaymentMethod, r.PaidAt, r.InvoiceNumber, r.Ettn, r.Notes, r.CreatedAt);
}
