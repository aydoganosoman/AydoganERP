using System;

namespace BuildingBlocks.Domain.Interfaces;

public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? CompanyId { get; }
    void SetTenant(Guid tenantId);
    void SetCompany(Guid companyId);
}
