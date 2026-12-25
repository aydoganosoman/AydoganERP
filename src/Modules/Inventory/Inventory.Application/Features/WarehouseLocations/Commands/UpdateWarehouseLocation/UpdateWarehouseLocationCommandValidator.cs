using FluentValidation;

namespace Inventory.Application.Features.WarehouseLocations.Commands.UpdateWarehouseLocation;

public class UpdateWarehouseLocationCommandValidator : AbstractValidator<UpdateWarehouseLocationCommand>
{
    public UpdateWarehouseLocationCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.LocationId).NotEmpty();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Barcode).MaximumLength(64).When(c => c.Barcode != null);
    }
}
