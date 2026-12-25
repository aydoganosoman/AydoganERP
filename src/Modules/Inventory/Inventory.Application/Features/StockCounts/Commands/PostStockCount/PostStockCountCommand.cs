using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;

namespace Inventory.Application.Features.StockCounts.Commands.PostStockCount;

public record PostStockCountCommand(Guid Id) : ICommand<StockCountDto>, IInventoryRequest;
