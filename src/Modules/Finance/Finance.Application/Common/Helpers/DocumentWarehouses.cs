using BuildingBlocks.Domain.Common;
using Inventory.Contracts;

namespace Finance.Application.Common.Helpers;

/// <summary>Validates optional header and per-line warehouse IDs against the inventory module.</summary>
public static class DocumentWarehouses
{
    public static async Task EnsureKnownActiveAsync(
        IWarehouseDirectory? directory,
        Guid? headerWarehouseId,
        IEnumerable<Guid?> lineWarehouseIds,
        CancellationToken cancellationToken)
    {
        var ids = lineWarehouseIds
            .Append(headerWarehouseId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (ids.Count == 0 || directory is null)
        {
            return;
        }

        var found = await directory.GetAsync(ids, cancellationToken);
        var byId = found.ToDictionary(w => w.Id);

        foreach (var id in ids)
        {
            if (!byId.TryGetValue(id, out var warehouse))
            {
                throw new DomainException($"{id} numaralı depo bulunamadı.");
            }

            if (!warehouse.IsActive)
            {
                throw new DomainException($"'{warehouse.Code}' deposu pasif durumda.");
            }
        }
    }
}
