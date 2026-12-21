using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Commands.CreateTenantBillingRecord;

public record CreateTenantBillingRecordCommand(
    Guid TenantId,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    CurrencyCode Currency,
    BillingPaymentStatus PaymentStatus,
    BillingPaymentMethod PaymentMethod,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes,
    bool ExtendLicenseToPeriodEnd = false) : ICommand<TenantBillingRecordDto>;
