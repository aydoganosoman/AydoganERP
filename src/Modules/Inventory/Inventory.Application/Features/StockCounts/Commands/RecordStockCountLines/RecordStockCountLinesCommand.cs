using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;

namespace Inventory.Application.Features.StockCounts.Commands.RecordStockCountLines;

public record RecordStockCountLineItem(Guid ProductId, decimal CountedQuantity, string? Notes = null);

public record RecordStockCountLinesCommand(Guid CountId, IReadOnlyList<RecordStockCountLineItem> Lines)
    : ICommand<StockCountDto>, IInventoryRequest;
