using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockVouchers.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockVouchers.Commands.CreateStockVoucher;

public class CreateStockVoucherCommandHandler(IInventoryDbContext db, ICurrentUserService user)
    : ICommandHandler<CreateStockVoucherCommand, StockVoucherDto>
{
    public async Task<StockVoucherDto> Handle(CreateStockVoucherCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        Warehouse? targetWarehouse = null;
        if (request.TargetWarehouseId.HasValue)
        {
            targetWarehouse = await db.ExecuteWithCompanyBranchScopeAsync(
                () => StockLedgerService.ResolveActiveWarehouseAsync(db, request.TargetWarehouseId.Value, cancellationToken),
                cancellationToken);
            if (targetWarehouse.BranchId != warehouse.BranchId && request.AutoReceive && !user.CanAccessAllBranches)
            {
                throw new DomainException(
                    "Farklı şubeler arası transferde tek adımlı otomatik teslim alma yalnızca şirket geneli yetkililer tarafından kullanılabilir; iki adımlı (sevkiyat + teslim alma) transfer seçin.");
            }
        }

        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Sku, p.ProductType })
            .ToListAsync(cancellationToken);

        var missing = productIds.FirstOrDefault(id => products.All(p => p.Id != id));
        if (missing != Guid.Empty)
        {
            throw new KeyNotFoundException($"{missing} numaralı ürün bulunamadı.");
        }

        var service = products.FirstOrDefault(p => p.ProductType != ProductType.Goods);
        Guard.Against(service is not null, $"'{service?.Sku}' hizmet kartıdır; stok fişine eklenemez.");

        var voucherYear = (request.VoucherDate.Kind == DateTimeKind.Utc ? request.VoucherDate.AddHours(3) : request.VoucherDate).Year;
        var voucherNumber = string.IsNullOrWhiteSpace(request.VoucherNumber)
            ? await db.NextVoucherNumberAsync(StockVoucherPrefixes.For(request.VoucherType), voucherYear, cancellationToken)
            : request.VoucherNumber.Trim().ToUpperInvariant();

        Guard.Against(
            await db.ExecuteWithCompanyBranchScopeAsync(
                () => db.StockVouchers.AnyAsync(v => v.VoucherNumber == voucherNumber, cancellationToken),
                cancellationToken),
            $"'{voucherNumber}' numaralı stok fişi zaten mevcut.");

        var voucher = StockVoucher.Create(
            Guid.NewGuid(),
            voucherNumber,
            request.VoucherType,
            warehouse.Id,
            targetWarehouse?.Id,
            request.AutoReceive,
            request.VoucherDate,
            request.ReasonCode,
            request.ReferenceDocument,
            request.Notes);
        voucher.BranchId = warehouse.BranchId;
        voucher.TargetBranchId = targetWarehouse?.BranchId;
        voucher.ReplaceLines(request.Lines.Select(l => l.ToDomain()));

        db.StockVouchers.Add(voucher);
        await db.SaveChangesAsync(cancellationToken);

        return StockVoucherDto.From(voucher);
    }
}
