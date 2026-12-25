using FluentValidation;

namespace Inventory.Application.Features.StockLots.Commands.UpdateStockLot;

public class UpdateStockLotCommandValidator : AbstractValidator<UpdateStockLotCommand>
{
    public UpdateStockLotCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(500).When(c => c.Notes != null);
        RuleFor(c => c)
            .Must(c => !c.ManufactureDate.HasValue || !c.ExpiryDate.HasValue || c.ManufactureDate <= c.ExpiryDate)
            .WithMessage("Üretim tarihi son kullanma tarihinden büyük olamaz.");
    }
}
