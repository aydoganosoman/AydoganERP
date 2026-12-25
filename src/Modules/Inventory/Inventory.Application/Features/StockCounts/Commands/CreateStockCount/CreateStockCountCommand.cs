using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;

namespace Inventory.Application.Features.StockCounts.Commands.CreateStockCount;

public record CreateStockCountCommand(
    Guid WarehouseId,
    DateTime CountDate,
    IReadOnlyList<Guid>? ProductIds = null,
    bool IncludeZeroBalances = false,
    string? Notes = null)
    : ICommand<StockCountDto>, IInventoryRequest;
