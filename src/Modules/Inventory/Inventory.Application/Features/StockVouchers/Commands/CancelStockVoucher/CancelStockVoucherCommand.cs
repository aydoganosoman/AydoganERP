using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;

namespace Inventory.Application.Features.StockVouchers.Commands.CancelStockVoucher;

public record CancelStockVoucherCommand(Guid Id, string? Reason = null) : ICommand<StockVoucherDto>, IInventoryRequest;
