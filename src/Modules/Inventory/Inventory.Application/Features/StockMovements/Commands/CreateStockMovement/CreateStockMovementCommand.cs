using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;

public record CreateStockMovementCommand(
    Guid ProductId,
    decimal Quantity,
    StockMovementType MovementType,
    string? ReferenceDocument = null,
    string? Notes = null,
    string? UnitCode = null,
    DateTime? MovedAt = null,
    Guid? WarehouseId = null,
    decimal? UnitCost = null,
    string? ReasonCode = null,
    Guid? LocationId = null,
    string? LotNumber = null,
    DateOnly? ExpiryDate = null,
    IReadOnlyList<string>? SerialNumbers = null)
    : ICommand<StockMovementDto>, IInventoryRequest;
