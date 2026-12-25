using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Features.StockVouchers.Commands.DeleteStockVoucher;

public record DeleteStockVoucherCommand(Guid Id) : ICommand<bool>, IInventoryRequest;
