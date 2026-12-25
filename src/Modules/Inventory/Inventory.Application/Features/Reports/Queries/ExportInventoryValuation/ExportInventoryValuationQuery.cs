using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;

namespace Inventory.Application.Features.Reports.Queries.ExportInventoryValuation;

public record ExportInventoryValuationQuery(
    Guid? WarehouseId = null,
    Guid? CategoryId = null,
    bool NonZeroOnly = true)
    : IQuery<FileExportResult>, IInventoryRequest;
