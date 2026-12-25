using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockCounts.Queries.GetStockCountById;

public class GetStockCountByIdQueryHandler(IInventoryDbContext db)
    : IQueryHandler<GetStockCountByIdQuery, StockCountDto>
{
    public async Task<StockCountDto> Handle(GetStockCountByIdQuery request, CancellationToken cancellationToken)
    {
        var count = await db.StockCounts.AsNoTracking()
            .Include(c => c.Lines)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok sayımı bulunamadı.");

        return StockCountDto.From(count);
    }
}
