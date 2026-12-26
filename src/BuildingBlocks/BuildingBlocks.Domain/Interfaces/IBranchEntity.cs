using System;

namespace BuildingBlocks.Domain.Interfaces;

/// <summary>Business data that belongs strictly to one branch inside a company.</summary>
public interface IBranchEntity : ICompanyEntity
{
    Guid BranchId { get; set; }
}
