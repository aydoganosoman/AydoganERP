using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockReservations.Dtos;

public record StockReservationDto(
    Guid Id,
    Guid WarehouseId,
    Guid ProductId,
    decimal Quantity,
    StockReservationStatus Status,
    string? ReferenceType,
    Guid? ReferenceId,
    string? ReferenceNumber,
    DateTime? ExpiresAt,
    string? Notes,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? ResolvedAt)
{
    public static StockReservationDto From(StockReservation r) =>
        new(
            r.Id, r.WarehouseId, r.ProductId, r.Quantity, r.Status,
            r.ReferenceType, r.ReferenceId, r.ReferenceNumber, r.ExpiresAt,
            r.Notes, r.CreatedAt, r.UpdatedAt, r.ResolvedAt);
}
