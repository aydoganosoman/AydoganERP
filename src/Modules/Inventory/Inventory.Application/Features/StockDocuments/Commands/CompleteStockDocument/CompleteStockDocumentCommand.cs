using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Dtos;

namespace Inventory.Application.Features.StockDocuments.Commands.CompleteStockDocument;

/// <summary>
/// Posts what a document has not moved yet: after a unit was added to a product card, or after the company turned the setting
/// on. Products it has already moved are left as they are.
/// </summary>
public record CompleteStockDocumentCommand(string SourceType, Guid SourceId)
    : ICommand<StockDocumentDto>, IInventoryRequest;
