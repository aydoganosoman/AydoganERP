using FluentValidation;

namespace Inventory.Application.Features.StockLots.Commands.CreateStockLot;

public class CreateStockLotCommandValidator : AbstractValidator<CreateStockLotCommand>
{
    public CreateStockLotCommandValidator()
    {
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.LotNumber).NotEmpty().MaximumLength(60);
        RuleFor(c => c.UnitCost).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Notes).MaximumLength(500).When(c => c.Notes != null);
        RuleFor(c => c)
            .Must(c => !c.ManufactureDate.HasValue || !c.ExpiryDate.HasValue || c.ManufactureDate <= c.ExpiryDate)
            .WithMessage("Üretim tarihi son kullanma tarihinden büyük olamaz.");
    }
}
