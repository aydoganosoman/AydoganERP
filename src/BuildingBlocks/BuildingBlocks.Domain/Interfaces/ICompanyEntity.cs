using System;

namespace BuildingBlocks.Domain.Interfaces;

/// <summary>Business data that belongs to one company inside a tenant.</summary>
public interface ICompanyEntity : ITenantEntity
{
    Guid CompanyId { get; set; }
}
