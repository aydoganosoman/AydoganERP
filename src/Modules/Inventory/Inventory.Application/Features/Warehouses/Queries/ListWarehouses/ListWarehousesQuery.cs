using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Warehouses.Queries.ListWarehouses;

public record ListWarehousesQuery(bool? IsActive = null, WarehouseType? Type = null, string? Q = null, Guid? BranchId = null)
    : IQuery<IReadOnlyList<WarehouseDto>>, IInventoryRequest;
