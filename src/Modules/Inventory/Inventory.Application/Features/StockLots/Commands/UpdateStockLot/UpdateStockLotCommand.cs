using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockLots.Dtos;

namespace Inventory.Application.Features.StockLots.Commands.UpdateStockLot;

public record UpdateStockLotCommand(
    Guid Id,
    DateOnly? ManufactureDate = null,
    DateOnly? ExpiryDate = null,
    Guid? LocationId = null,
    bool IsQuarantined = false,
    string? Notes = null)
    : ICommand<StockLotDto>, IInventoryRequest;
