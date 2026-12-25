using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.WarehouseLocations.Dtos;

namespace Inventory.Application.Features.WarehouseLocations.Queries.ListWarehouseLocations;

public record ListWarehouseLocationsQuery(Guid WarehouseId, bool? IsActive = null, string? Q = null)
    : IQuery<IReadOnlyList<WarehouseLocationDto>>, IInventoryRequest;
