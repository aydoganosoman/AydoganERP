using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.TenantBilling.Commands.CreateTenantBillingRecord;

public record CreateTenantBillingRecordCommand(
    Guid TenantId,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    string Currency,
    BillingPaymentStatus PaymentStatus,
    BillingPaymentMethod PaymentMethod,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes,
    bool ExtendLicenseToPeriodEnd = false) : ICommand<TenantBillingRecordDto>;
