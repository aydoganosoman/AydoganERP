using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockVouchers.Commands.DeleteStockVoucher;

public class DeleteStockVoucherCommandHandler(IInventoryDbContext db)
    : ICommandHandler<DeleteStockVoucherCommand, bool>
{
    public async Task<bool> Handle(DeleteStockVoucherCommand request, CancellationToken cancellationToken)
    {
        var voucher = await db.StockVouchers.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok fişi bulunamadı.");

        voucher.EnsureCanDelete();
        db.StockVouchers.Remove(voucher);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
