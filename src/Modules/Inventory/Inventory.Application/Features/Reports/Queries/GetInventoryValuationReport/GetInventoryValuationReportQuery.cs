using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;

namespace Inventory.Application.Features.Reports.Queries.GetInventoryValuationReport;

public record GetInventoryValuationReportQuery(
    Guid? WarehouseId = null,
    Guid? CategoryId = null,
    bool NonZeroOnly = true)
    : IQuery<InventoryValuationReportDto>, IInventoryRequest;
