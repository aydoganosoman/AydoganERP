using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;

namespace Inventory.Application.Features.Reports.Queries.ExportStockStatement;

public record ExportStockStatementQuery(
    Guid? WarehouseId = null,
    Guid? ProductId = null,
    DateTime? From = null,
    DateTime? To = null)
    : IQuery<FileExportResult>, IInventoryRequest;
