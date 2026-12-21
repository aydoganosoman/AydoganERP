using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.TenantBilling.Dtos;

namespace TenantManagement.Application.Features.TenantBilling.Queries.ListTenantBillingRecords;

public record ListTenantBillingRecordsQuery(Guid TenantId) : IQuery<IReadOnlyList<TenantBillingRecordDto>>;
