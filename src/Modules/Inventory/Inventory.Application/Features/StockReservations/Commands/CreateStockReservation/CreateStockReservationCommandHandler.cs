using System.Globalization;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockReservations.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockReservations.Commands.CreateStockReservation;

public class CreateStockReservationCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateStockReservationCommand, StockReservationDto>
{
    public async Task<StockReservationDto> Handle(CreateStockReservationCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        await db.LockProductsAsync([request.ProductId], cancellationToken);
        await db.LockWarehouseStocksAsync([warehouse.Id], [request.ProductId], cancellationToken);

        var product = await db.Products.Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");

        Guard.Against(product.ProductType != ProductType.Goods, "Hizmet kartlarında stok rezervasyonu yapılamaz.");

        var unit = product.FindUnit(request.UnitCode);
        var enteredUnitCode = string.IsNullOrWhiteSpace(request.UnitCode) ? null : request.UnitCode.Trim().ToUpperInvariant();
        if (enteredUnitCode is not null && enteredUnitCode != product.UnitCode && unit is null)
        {
            throw new DomainException($"{product.Sku}: '{enteredUnitCode}' birimi ürün kartında tanımlı değil.");
        }

        var baseQty = Math.Round(request.Quantity * (unit?.Multiplier ?? 1m), 4, MidpointRounding.AwayFromZero);
        Guard.Against(baseQty <= 0, "Rezervasyon miktarı pozitif olmalıdır.");

        var stock = await StockLedgerService.GetOrCreateWarehouseStockAsync(db, warehouse.Id, product.Id, cancellationToken, warehouse.BranchId);
        Guard.Against(
            stock.AvailableQuantity < baseQty,
            $"{product.Sku} ({product.Name}) [{warehouse.Code}]: yeterli kullanılabilir stok yok " +
            $"(kullanılabilir {stock.AvailableQuantity.ToString("0.####", CultureInfo.InvariantCulture)}, " +
            $"talep {baseQty.ToString("0.####", CultureInfo.InvariantCulture)}).");

        stock.AdjustReserved(baseQty);
        var reservation = StockReservation.Create(
            Guid.NewGuid(), warehouse.Id, product.Id, baseQty,
            request.ReferenceType, request.ReferenceId, request.ReferenceNumber,
            request.ExpiresAt, request.Notes);
        reservation.BranchId = warehouse.BranchId;

        db.StockReservations.Add(reservation);
        await db.SaveChangesAsync(cancellationToken);

        return StockReservationDto.From(reservation);
    }
}
