using System;

namespace BuildingBlocks.Domain.Interfaces;

public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
