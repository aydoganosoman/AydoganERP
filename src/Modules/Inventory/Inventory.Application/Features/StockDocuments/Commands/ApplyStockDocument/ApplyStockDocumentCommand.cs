using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Commands.ApplyStockDocument;

/// <summary>A document was issued elsewhere; move its goods once, if the company lets documents do that.</summary>
public record ApplyStockDocumentCommand(
    string SourceType,
    Guid SourceId,
    string? Reference,
    StockMovementType MovementType,
    DateTime MovedAt,
    IReadOnlyList<StockDocumentLine> Lines,
    bool CoveredByDespatches = false,
    Guid? DefaultWarehouseId = null
) : ICommand<StockDocumentDto>, IInventoryRequest;
