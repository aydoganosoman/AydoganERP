using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Dtos;

namespace Inventory.Application.Features.StockDocuments.Queries.GetStockDocument;

public record GetStockDocumentQuery(string SourceType, Guid SourceId)
    : IQuery<StockDocumentDto>, IInventoryRequest;
