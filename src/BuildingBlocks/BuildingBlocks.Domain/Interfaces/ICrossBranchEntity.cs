using System;

namespace BuildingBlocks.Domain.Interfaces;

/// <summary>
/// Business data that may span two branches (e.g. inter-branch stock transfers or account transfers).
/// Visible to both the source (<see cref="IBranchEntity.BranchId"/>) and target (<see cref="TargetBranchId"/>) branches.
/// </summary>
public interface ICrossBranchEntity : IBranchEntity
{
    Guid? TargetBranchId { get; set; }
}
