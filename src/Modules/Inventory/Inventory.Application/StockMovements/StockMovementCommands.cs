using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.StockMovements;

public record CreateStockMovementCommand(
    Guid ProductId,
    decimal Quantity,
    StockMovementType MovementType,
    string? ReferenceDocument = null,
    string? Notes = null,
    string? UnitCode = null,
    DateTime? MovedAt = null)
    : IRequest<StockMovementDto>, IInventoryRequest;

public class CreateStockMovementValidator : AbstractValidator<CreateStockMovementCommand>
{
    public CreateStockMovementValidator()
    {
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.MovementType).IsInEnum().NotEqual(StockMovementType.Opening)
            .WithMessage("Açılış hareketini sistem oluşturur; elle girilemez.");
        RuleFor(c => c.Quantity).NotEqual(0).WithMessage("Miktar sıfır olamaz.");
        RuleFor(c => c.ReferenceDocument).MaximumLength(100).When(c => c.ReferenceDocument != null);
        RuleFor(c => c.Quantity).PrecisionScale(14, 4, false).WithMessage("Miktar en çok 4 ondalık basamak içerebilir.");
        RuleFor(c => c.UnitCode).MaximumLength(10).When(c => c.UnitCode != null);
        RuleFor(c => c.Notes).MaximumLength(500).When(c => c.Notes != null);
        RuleFor(c => c.MovedAt).Must(d => d!.Value <= DateTime.UtcNow.AddDays(1))
            .When(c => c.MovedAt.HasValue).WithMessage("Hareket tarihi gelecekte olamaz.");
    }
}

public class CreateStockMovementHandler(IInventoryDbContext db) : IRequestHandler<CreateStockMovementCommand, StockMovementDto>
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
