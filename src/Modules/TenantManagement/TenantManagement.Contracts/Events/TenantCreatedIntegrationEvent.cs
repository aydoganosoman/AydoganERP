using System;

namespace TenantManagement.Contracts.Events;

public record TenantCreatedIntegrationEvent(
    Guid TenantId,
    string Name,
    string Subdomain,
    string? CustomDomain,
    Guid? OwnerUserId,
    Guid? DefaultCompanyId = null
);
