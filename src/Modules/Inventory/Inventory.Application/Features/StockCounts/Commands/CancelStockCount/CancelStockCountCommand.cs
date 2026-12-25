using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;

namespace Inventory.Application.Features.StockCounts.Commands.CancelStockCount;

public record CancelStockCountCommand(Guid Id, string? Reason = null) : ICommand<StockCountDto>, IInventoryRequest;
