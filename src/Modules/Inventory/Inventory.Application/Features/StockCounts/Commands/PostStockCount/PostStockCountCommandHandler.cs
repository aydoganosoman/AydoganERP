using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockCounts.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using CompanySettings.Contracts.Enums;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockCounts.Commands.PostStockCount;

public class PostStockCountCommandHandler(IInventoryDbContext db)
    : ICommandHandler<PostStockCountCommand, StockCountDto>
{
    public async Task<StockCountDto> Handle(PostStockCountCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.Id, cancellationToken);
        var count = await db.StockCounts.Include(c => c.Lines)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.Id} numaralı stok sayımı bulunamadı.");

        count.EnsureReadyToPost();

        var varianceLines = count.Lines
            .Where(l => l.VarianceQuantity.HasValue && l.VarianceQuantity.Value != 0m)
            .OrderBy(l => l.LineNumber)
            .ToList();

        var now = DateTime.UtcNow;
        StockVoucher? voucher = null;

        if (varianceLines.Count > 0)
        {
            var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, count.WarehouseId, cancellationToken);
            var year = (now.AddHours(3)).Year;
            var voucherNumber = await db.NextVoucherNumberAsync(StockVoucherPrefixes.For(StockVoucherType.Adjustment), year, cancellationToken);

            voucher = StockVoucher.Create(
                Guid.NewGuid(),
                voucherNumber,
                StockVoucherType.Adjustment,
                warehouse.Id,
                targetWarehouseId: null,
                autoReceive: true,
                voucherDate: count.CountDate,
                reasonCode: "SAYIM",
                referenceDocument: count.CountNumber,
                notes: $"{count.CountNumber} sayım fark düzeltmesi");
            voucher.ReplaceLines(varianceLines.Select(l =>
                new StockVoucherLineData(l.ProductId, l.VarianceQuantity!.Value, null, l.UnitCost, l.Notes)));
            db.StockVouchers.Add(voucher);

            var productIds = varianceLines.Select(l => l.ProductId).Distinct().OrderBy(id => id).ToArray();
            await db.LockProductsAsync(productIds, cancellationToken);
            await db.LockWarehouseStocksAsync([warehouse.Id], productIds, cancellationToken);

            var products = await db.Products.Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            foreach (var line in varianceLines)
            {
                if (!products.TryGetValue(line.ProductId, out var product))
                {
                    throw new KeyNotFoundException($"{line.ProductId} numaralı ürün bulunamadı.");
                }

                await StockLedgerService.ApplyMovementAsync(
                    db,
                    product,
                    warehouse,
                    line.VarianceQuantity!.Value,
                    StockMovementType.Adjustment,
                    NegativeStockPolicy.Allow,
                    throwOnBlock: false,
                    referenceDocument: count.CountNumber,
                    notes: line.Notes ?? $"{count.CountNumber} sayım farkı",
                    movedAt: count.CountDate,
                    sourceType: StockMovement.SourceVoucher,
                    sourceId: voucher.Id,
                    voucherId: voucher.Id,
                    unitCost: line.UnitCost > 0 ? line.UnitCost : null,
                    reasonCode: "SAYIM",
                    cancellationToken: cancellationToken);
            }

            voucher.MarkPosted(now);
        }

        count.MarkPosted(now, voucher?.Id);
        await db.SaveChangesAsync(cancellationToken);

        return StockCountDto.From(count);
    }
}
