using BuildingBlocks.Domain.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Common.Helpers;

public sealed record LotAllocationPick(
    Guid LotId,
    string LotNumber,
    Guid? LocationId,
    DateOnly? ExpiryDate,
    decimal AllocatedQuantity,
    decimal AvailableBefore);

public sealed record LotAllocationPlan(
    IReadOnlyList<LotAllocationPick> Picks,
    decimal RequestedQuantity,
    decimal AllocatedQuantity,
    decimal ShortfallQuantity);

/// <summary>Computes lot picking suggestions using FEFO (First Expired, First Out) or FIFO (First In, First Out).</summary>
public static class LotAllocationService
{
    public static LotAllocationPlan Suggest(
        IEnumerable<StockLot> lots,
        decimal requiredQuantity,
        LotAllocationStrategy strategy,
        DateOnly today)
    {
        Guard.Against(requiredQuantity <= 0, "Talep edilen miktar pozitif olmalıdır.");

        var eligible = lots.Where(l => !l.IsQuarantined && !l.IsExpired(today) && l.AvailableQuantity > 0);
        var ordered = strategy == LotAllocationStrategy.Fefo
            ? eligible
                .OrderByDescending(l => l.ExpiryDate.HasValue)
                .ThenBy(l => l.ExpiryDate)
                .ThenBy(l => l.CreatedAt)
                .ThenBy(l => l.LotNumber)
            : eligible
                .OrderBy(l => l.CreatedAt)
                .ThenBy(l => l.ManufactureDate)
                .ThenBy(l => l.LotNumber);

        var remaining = requiredQuantity;
        var picks = new List<LotAllocationPick>();

        foreach (var lot in ordered)
        {
            if (remaining <= 0)
            {
                break;
            }

            var take = Math.Min(remaining, lot.AvailableQuantity);
            picks.Add(new LotAllocationPick(lot.Id, lot.LotNumber, lot.LocationId, lot.ExpiryDate, take, lot.AvailableQuantity));
            remaining -= take;
        }

        var allocated = requiredQuantity - remaining;
        return new LotAllocationPlan(picks, requiredQuantity, allocated, remaining);
    }
}
