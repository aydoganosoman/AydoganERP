using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;

namespace Inventory.Application.Features.StockVouchers.Commands.DispatchStockVoucher;

public record DispatchStockVoucherCommand(Guid Id) : ICommand<StockVoucherDto>, IInventoryRequest;
