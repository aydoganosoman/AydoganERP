using BuildingBlocks.Application.Messaging;

namespace TenantManagement.Application.Features.TenantBilling.Commands.DeleteTenantBillingRecord;

public record DeleteTenantBillingRecordCommand(Guid TenantId, Guid RecordId) : ICommand<bool>;
