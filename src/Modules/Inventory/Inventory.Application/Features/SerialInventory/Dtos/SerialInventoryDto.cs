using Inventory.Domain.Entities;

namespace Inventory.Application.Features.SerialInventory.Dtos;

public record SerialInventoryDto(Guid Id, Guid ProductId, string SerialNumber, SerialStatus Status, DateTime UpdatedAt)
{
    public static SerialInventoryDto From(Domain.Entities.SerialInventory si) =>
        new(si.Id, si.ProductId, si.SerialNumber, si.Status, si.UpdatedAt);
}
