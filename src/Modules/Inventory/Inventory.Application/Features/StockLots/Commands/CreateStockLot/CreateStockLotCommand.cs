using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockLots.Dtos;

namespace Inventory.Application.Features.StockLots.Commands.CreateStockLot;

public record CreateStockLotCommand(
    Guid ProductId,
    Guid WarehouseId,
    string LotNumber,
    Guid? LocationId = null,
    DateOnly? ManufactureDate = null,
    DateOnly? ExpiryDate = null,
    decimal UnitCost = 0,
    string? Notes = null,
    bool IsQuarantined = false)
    : ICommand<StockLotDto>, IInventoryRequest;
