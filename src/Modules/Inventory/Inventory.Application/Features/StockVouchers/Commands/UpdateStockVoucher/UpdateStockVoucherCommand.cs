using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Common;
using Inventory.Application.Features.StockVouchers.Dtos;

namespace Inventory.Application.Features.StockVouchers.Commands.UpdateStockVoucher;

public record UpdateStockVoucherCommand(
    Guid Id,
    Guid WarehouseId,
    DateTime VoucherDate,
    IReadOnlyList<StockVoucherLineInput> Lines,
    Guid? TargetWarehouseId = null,
    bool AutoReceive = true,
    string? ReasonCode = null,
    string? ReferenceDocument = null,
    string? Notes = null)
    : ICommand<StockVoucherDto>, IInventoryRequest;
