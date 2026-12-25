using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.SerialInventory.Dtos;

public record SerialInventoryDto(
    Guid Id,
    Guid ProductId,
    string SerialNumber,
    SerialStatus Status,
    DateTime UpdatedAt,
    Guid? WarehouseId = null,
    Guid? LocationId = null,
    Guid? LotId = null)
{
    public static SerialInventoryDto From(Domain.Entities.SerialInventory si) =>
        new(si.Id, si.ProductId, si.SerialNumber, si.Status, si.UpdatedAt, si.WarehouseId, si.LocationId, si.LotId);
}
