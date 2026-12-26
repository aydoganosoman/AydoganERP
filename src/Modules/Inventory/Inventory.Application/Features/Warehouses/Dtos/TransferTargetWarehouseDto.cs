namespace Inventory.Application.Features.Warehouses.Dtos;

public sealed record TransferTargetWarehouseDto(
    Guid Id,
    string Code,
    string Name,
    Guid BranchId,
    string? BranchCode,
    string? BranchName);
