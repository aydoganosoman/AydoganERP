using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;

namespace Inventory.Application.Features.StockVouchers.Queries.GetStockVoucherById;

public record GetStockVoucherByIdQuery(Guid Id) : IQuery<StockVoucherDto>, IInventoryRequest;
