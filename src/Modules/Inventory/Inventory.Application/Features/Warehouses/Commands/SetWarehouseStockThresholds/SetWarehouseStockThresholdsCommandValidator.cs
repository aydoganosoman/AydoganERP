using FluentValidation;

namespace Inventory.Application.Features.Warehouses.Commands.SetWarehouseStockThresholds;

public class SetWarehouseStockThresholdsCommandValidator : AbstractValidator<SetWarehouseStockThresholdsCommand>
{
    public SetWarehouseStockThresholdsCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.MinStockLevel).GreaterThanOrEqualTo(0).When(c => c.MinStockLevel.HasValue);
        RuleFor(c => c.MaxStockLevel).GreaterThanOrEqualTo(0).When(c => c.MaxStockLevel.HasValue);
        RuleFor(c => c)
            .Must(c => !c.MinStockLevel.HasValue || !c.MaxStockLevel.HasValue || c.MinStockLevel <= c.MaxStockLevel)
            .WithMessage("Minimum stok seviyesi maksimum stok seviyesinden büyük olamaz.");
    }
}
