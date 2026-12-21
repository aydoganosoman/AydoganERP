using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;

public record CreateStockMovementCommand(
    Guid ProductId,
    decimal Quantity,
    StockMovementType MovementType,
    string? ReferenceDocument = null,
    string? Notes = null,
    string? UnitCode = null,
    DateTime? MovedAt = null)
    : ICommand<StockMovementDto>, IInventoryRequest;
