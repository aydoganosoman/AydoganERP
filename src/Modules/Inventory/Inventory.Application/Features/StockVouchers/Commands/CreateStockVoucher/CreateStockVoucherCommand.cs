using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Common;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.CreateStockVoucher;

public record CreateStockVoucherCommand(
    StockVoucherType VoucherType,
    Guid WarehouseId,
    DateTime VoucherDate,
    IReadOnlyList<StockVoucherLineInput> Lines,
    Guid? TargetWarehouseId = null,
    bool AutoReceive = true,
    string? VoucherNumber = null,
    string? ReasonCode = null,
    string? ReferenceDocument = null,
    string? Notes = null)
    : ICommand<StockVoucherDto>, IInventoryRequest;
