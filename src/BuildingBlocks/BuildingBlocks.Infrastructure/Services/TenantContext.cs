using System;
using BuildingBlocks.Domain.Interfaces;

namespace BuildingBlocks.Infrastructure.Services;

public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }

    public void SetTenant(Guid tenantId)
    {
        TenantId = tenantId;
    }
}
