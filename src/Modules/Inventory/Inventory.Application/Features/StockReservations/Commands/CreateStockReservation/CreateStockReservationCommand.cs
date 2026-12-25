using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockReservations.Dtos;

namespace Inventory.Application.Features.StockReservations.Commands.CreateStockReservation;

public record CreateStockReservationCommand(
    Guid WarehouseId,
    Guid ProductId,
    decimal Quantity,
    string? UnitCode = null,
    string? ReferenceType = null,
    Guid? ReferenceId = null,
    string? ReferenceNumber = null,
    DateTime? ExpiresAt = null,
    string? Notes = null)
    : ICommand<StockReservationDto>, IInventoryRequest;
