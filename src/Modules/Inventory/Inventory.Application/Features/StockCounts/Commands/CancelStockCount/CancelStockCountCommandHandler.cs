using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockCounts.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockCounts.Commands.CancelStockCount;

public class CancelStockCountCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CancelStockCountCommand, StockCountDto>
{
    public async Task<StockCountDto> Handle(CancelStockCountCommand request, CancellationToken cancellationToken)
    {
        var count = await db.StockCounts.Include(c => c.Lines)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok sayımı bulunamadı.");

        count.MarkCancelled(DateTime.UtcNow, request.Reason);
        await db.SaveChangesAsync(cancellationToken);

        return StockCountDto.From(count);
    }
}
