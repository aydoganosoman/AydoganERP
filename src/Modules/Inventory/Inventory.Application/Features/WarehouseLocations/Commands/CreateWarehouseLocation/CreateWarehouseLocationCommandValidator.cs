using FluentValidation;

namespace Inventory.Application.Features.WarehouseLocations.Commands.CreateWarehouseLocation;

public class CreateWarehouseLocationCommandValidator : AbstractValidator<CreateWarehouseLocationCommand>
{
    public CreateWarehouseLocationCommandValidator()
    {
        RuleFor(c => c.WarehouseId).NotEmpty();
        RuleFor(c => c.Code).NotEmpty().MaximumLength(30);
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Barcode).MaximumLength(64).When(c => c.Barcode != null);
        RuleFor(c => c.Latitude).InclusiveBetween(-90m, 90m).When(c => c.Latitude.HasValue);
        RuleFor(c => c.Longitude).InclusiveBetween(-180m, 180m).When(c => c.Longitude.HasValue);
        RuleFor(c => c).Must(c => c.Latitude.HasValue == c.Longitude.HasValue)
            .WithMessage("Enlem ve boylam birlikte girilmelidir.");
    }
}
