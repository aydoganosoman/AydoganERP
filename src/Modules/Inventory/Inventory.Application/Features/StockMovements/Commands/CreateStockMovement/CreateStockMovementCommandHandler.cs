using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockMovements.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;

public class CreateStockMovementCommandHandler(IInventoryDbContext db)
    : ICommandHandler<CreateStockMovementCommand, StockMovementDto>
{
    public async Task<StockMovementDto> Handle(CreateStockMovementCommand request, CancellationToken cancellationToken)
    {
        await db.LockProductsAsync([request.ProductId], cancellationToken);
        var product = await db.Products.Include(p => p.Units).FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException($"{request.ProductId} numaralı ürün bulunamadı.");

        Guard.Against(product.ProductType != ProductType.Goods, "Hizmet kartlarında stok hareketi olmaz.");

        // The type sets the direction (a sale takes stock out whatever sign was typed); only adjustments and transfers keep it.
        var entered = request.MovementType.Signed(request.Quantity);

        // Stock is kept in the base unit; a quantity entered in another unit is converted with its multiplier.
        var unit = product.FindUnit(request.UnitCode);
        var baseQuantity = Math.Round(entered * (unit?.Multiplier ?? 1), 4, MidpointRounding.AwayFromZero);

        product.AdjustStock(baseQuantity);

        var movement = new StockMovement(
            Guid.NewGuid(), request.ProductId, baseQuantity,
            request.MovementType, request.ReferenceDocument, request.Notes,
            unit?.UnitCode, unit is null ? null : entered, request.MovedAt);

        db.StockMovements.Add(movement);
        await db.SaveChangesAsync(cancellationToken);

        return StockMovementDto.From(movement);
    }
}
