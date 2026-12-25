using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockReservations.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockReservations.Queries.ListStockReservations;

public record ListStockReservationsQuery(
    Guid? WarehouseId = null,
    Guid? ProductId = null,
    StockReservationStatus? Status = null,
    string? ReferenceType = null,
    Guid? ReferenceId = null,
    int Page = 1,
    int PageSize = 50)
    : IQuery<PagedResult<StockReservationDto>>, IInventoryRequest;
