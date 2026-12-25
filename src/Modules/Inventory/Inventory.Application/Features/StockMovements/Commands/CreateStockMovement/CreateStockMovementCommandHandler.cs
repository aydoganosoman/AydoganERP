using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Common.Helpers;
using Inventory.Application.Features.StockMovements.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;

public class CreateStockMovementCommandHandler(IInventoryDbContext db, IStockSettings settings)
    : ICommandHandler<CreateStockMovementCommand, StockMovementDto>
{
    public async Task<StockMovementDto> Handle(CreateStockMovementCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await StockLedgerService.ResolveActiveWarehouseAsync(db, request.WarehouseId, cancellationToken);
        await StockTraceabilityService.ValidateLocationAsync(db, warehouse.Id, request.LocationId, cancellationToken);
        await db.LockProductsAsync([request.ProductId], cancellationToken);
        await db.LockWarehouseStocksAsync([warehouse.Id], [request.ProductId], cancellationToken);

        var product = await db.Products.Include(p => p.Units).FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");

        Guard.Against(product.ProductType != ProductType.Goods, "Hizmet kartlarında stok hareketi olmaz.");

        // The type sets the direction (a sale takes stock out whatever sign was typed); only adjustments and transfers keep it.
        var entered = request.MovementType.Signed(request.Quantity);

        // Stock is kept in the base unit; a quantity entered in another unit is converted with its multiplier.
        var unit = product.FindUnit(request.UnitCode);
        var baseQuantity = Math.Round(entered * (unit?.Multiplier ?? 1), 4, MidpointRounding.AwayFromZero);

        var lotId = await StockTraceabilityService.ApplyLotAsync(
            db, product, warehouse.Id, request.LocationId, request.LotNumber, request.ExpiryDate,
            baseQuantity, request.UnitCost, cancellationToken);

        var serials = request.SerialNumbers ?? [];
        if (serials.Count > 0)
        {
            if (baseQuantity > 0)
            {
                await StockTraceabilityService.ApplySerialsForReceiptAsync(
                    db, product, warehouse.Id, request.LocationId, lotId, baseQuantity, serials, cancellationToken);
            }
            else
            {
                await StockTraceabilityService.ApplySerialsForIssueAsync(
                    db, product, warehouse.Id, baseQuantity, serials, cancellationToken);
            }
        }

        var policy = await StockLedgerService.ResolveNegativeStockPolicyAsync(
            warehouse, settings, db.CurrentDbTransaction, cancellationToken);

        var result = await StockLedgerService.ApplyMovementAsync(
            db,
            product,
            warehouse,
            baseQuantity,
            request.MovementType,
            policy,
            throwOnBlock: true,
            referenceDocument: request.ReferenceDocument,
            notes: request.Notes,
            unitCode: unit?.UnitCode,
            unitQuantity: unit is null ? null : entered,
            movedAt: request.MovedAt,
            unitCost: request.UnitCost,
            reasonCode: request.ReasonCode,
            locationId: request.LocationId,
            lotId: lotId,
            serialNumber: serials.Count == 1 ? Domain.Entities.SerialInventory.Normalize(serials[0]) : null,
            cancellationToken: cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return StockMovementDto.From(result.Movement!);
    }
}
