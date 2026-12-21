using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Dtos;

namespace Inventory.Application.Features.StockDocuments.Commands.CancelStockDocument;

/// <summary>A document was cancelled elsewhere; give back what it moved.</summary>
public record CancelStockDocumentCommand(string SourceType, Guid SourceId, string? Reference, DateTime CancelledAt)
    : ICommand<StockDocumentDto>, IInventoryRequest;
