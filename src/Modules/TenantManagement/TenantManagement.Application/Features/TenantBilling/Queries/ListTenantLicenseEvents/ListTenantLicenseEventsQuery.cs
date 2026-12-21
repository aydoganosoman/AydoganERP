using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.TenantBilling.Dtos;

namespace TenantManagement.Application.Features.TenantBilling.Queries.ListTenantLicenseEvents;

public record ListTenantLicenseEventsQuery(Guid TenantId, int Take = 50) : IQuery<IReadOnlyList<TenantLicenseEventDto>>;
