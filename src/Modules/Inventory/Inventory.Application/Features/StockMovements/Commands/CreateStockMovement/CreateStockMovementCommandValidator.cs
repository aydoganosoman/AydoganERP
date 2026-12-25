using FluentValidation;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockMovements.Commands.CreateStockMovement;

public class CreateStockMovementCommandValidator : AbstractValidator<CreateStockMovementCommand>
{
    public CreateStockMovementCommandValidator()
    {
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.MovementType).IsInEnum().NotEqual(StockMovementType.Opening)
            .WithMessage("Açılış hareketini sistem oluşturur; elle girilemez.");
        RuleFor(c => c.Quantity).NotEqual(0).WithMessage("Miktar sıfır olamaz.");
        RuleFor(c => c.ReferenceDocument).MaximumLength(100).When(c => c.ReferenceDocument != null);
        RuleFor(c => c.Quantity).PrecisionScale(14, 4, false).WithMessage("Miktar en çok 4 ondalık basamak içerebilir.");
        RuleFor(c => c.UnitCode).MaximumLength(10).When(c => c.UnitCode != null);
        RuleFor(c => c.Notes).MaximumLength(500).When(c => c.Notes != null);
        RuleFor(c => c.UnitCost).GreaterThanOrEqualTo(0).When(c => c.UnitCost.HasValue)
            .WithMessage("Birim maliyet negatif olamaz.");
        RuleFor(c => c.ReasonCode).MaximumLength(50).When(c => c.ReasonCode != null);
        RuleFor(c => c.MovedAt).Must(d => d!.Value <= DateTime.UtcNow.AddDays(1))
            .When(c => c.MovedAt.HasValue).WithMessage("Hareket tarihi gelecekte olamaz.");
    }
}
