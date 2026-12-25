using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;

namespace Inventory.Application.Features.StockVouchers.Commands.ReceiveStockVoucher;

public record ReceiveStockVoucherCommand(Guid Id) : ICommand<StockVoucherDto>, IInventoryRequest;
