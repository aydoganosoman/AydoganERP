using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockVouchers.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockVouchers.Queries.GetStockVoucherById;

public class GetStockVoucherByIdQueryHandler(IInventoryDbContext db)
    : IQueryHandler<GetStockVoucherByIdQuery, StockVoucherDto>
{
    public async Task<StockVoucherDto> Handle(GetStockVoucherByIdQuery request, CancellationToken cancellationToken)
    {
        var voucher = await db.StockVouchers.AsNoTracking()
            .Include(v => v.Lines)
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok fişi bulunamadı.");

        return StockVoucherDto.From(voucher);
    }
}
