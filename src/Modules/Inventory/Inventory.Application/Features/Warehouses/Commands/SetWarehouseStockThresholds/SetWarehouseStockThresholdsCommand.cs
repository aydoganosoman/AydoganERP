using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Warehouses.Dtos;

namespace Inventory.Application.Features.Warehouses.Commands.SetWarehouseStockThresholds;

public record SetWarehouseStockThresholdsCommand(
    Guid WarehouseId,
    Guid ProductId,
    decimal? MinStockLevel,
    decimal? MaxStockLevel)
    : ICommand<WarehouseStockDto>, IInventoryRequest;
