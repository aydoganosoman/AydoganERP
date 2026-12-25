using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;

namespace Inventory.Application.Features.Reports.Queries.GetIdleStockReport;

public record GetIdleStockReportQuery(
    Guid? WarehouseId = null,
    int IdleDays = 90,
    DateTime? From = null,
    DateTime? To = null)
    : IQuery<IReadOnlyList<IdleStockReportItemDto>>, IInventoryRequest;
