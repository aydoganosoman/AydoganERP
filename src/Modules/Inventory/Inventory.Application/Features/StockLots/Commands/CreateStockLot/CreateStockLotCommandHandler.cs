using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockLots.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockLots.Commands.CreateStockLot;

public class CreateStockLotCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateStockLotCommand, StockLotDto>
{
    public async Task<StockLotDto> Handle(CreateStockLotCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        await StockTraceabilityService.ValidateLocationAsync(db, warehouse.Id, request.LocationId, cancellationToken);

        var product = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");
        Guard.Against(!product.TrackLot, $"'{product.Sku}' ürün kartında lot takibi açık değil.");

        var lotNumber = StockLot.NormalizeLotNumber(request.LotNumber);
        Guard.Against(
            await db.StockLots.AnyAsync(
                l => l.WarehouseId == warehouse.Id && l.ProductId == product.Id && l.LotNumber == lotNumber, cancellationToken),
            $"'{lotNumber}' lot numarası bu depo ve ürün için zaten mevcut.");

        var lot = StockLot.Create(
            Guid.NewGuid(), product.Id, warehouse.Id, lotNumber,
            onHandQuantity: 0m, locationId: request.LocationId,
            manufactureDate: request.ManufactureDate, expiryDate: request.ExpiryDate,
            unitCost: request.UnitCost, notes: request.Notes, isQuarantined: request.IsQuarantined);
        lot.BranchId = warehouse.BranchId;

        db.StockLots.Add(lot);
        await db.SaveChangesAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        return StockLotDto.From(lot, today);
    }
}
