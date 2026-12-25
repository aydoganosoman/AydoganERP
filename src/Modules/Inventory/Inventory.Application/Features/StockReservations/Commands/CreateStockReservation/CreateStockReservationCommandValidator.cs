using FluentValidation;

namespace Inventory.Application.Features.StockReservations.Commands.CreateStockReservation;

public class CreateStockReservationCommandValidator : AbstractValidator<CreateStockReservationCommand>
{
    public CreateStockReservationCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.ProductId).NotEmpty();
        RuleFor(c => c.Quantity).GreaterThan(0).PrecisionScale(14, 4, false);
        RuleFor(c => c.UnitCode).MaximumLength(10).When(c => c.UnitCode != null);
        RuleFor(c => c.ReferenceType).MaximumLength(40).When(c => c.ReferenceType != null);
        RuleFor(c => c.ReferenceNumber).MaximumLength(100).When(c => c.ReferenceNumber != null);
        RuleFor(c => c.Notes).MaximumLength(500).When(c => c.Notes != null);
    }
}
