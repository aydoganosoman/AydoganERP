using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.TenantBilling.Commands.UpdateTenantBillingRecord;

public record UpdateTenantBillingRecordCommand(
    Guid TenantId,
    Guid RecordId,
    BillingPaymentStatus PaymentStatus,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes) : ICommand<TenantBillingRecordDto>;
