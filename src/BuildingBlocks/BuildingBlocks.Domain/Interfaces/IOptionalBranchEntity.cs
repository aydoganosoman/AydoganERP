using System;

namespace BuildingBlocks.Domain.Interfaces;

/// <summary>
/// Business data that may belong to one branch or be shared company-wide (<see cref="BranchId"/> is null).
/// Shared records are readable by every branch but mutable only by company-wide users.
/// </summary>
public interface IOptionalBranchEntity : ICompanyEntity
{
    Guid? BranchId { get; set; }
}
