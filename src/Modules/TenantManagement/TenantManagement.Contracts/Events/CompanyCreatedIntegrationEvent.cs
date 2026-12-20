using System;

namespace TenantManagement.Contracts.Events;

public record CompanyCreatedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    string Name
);
