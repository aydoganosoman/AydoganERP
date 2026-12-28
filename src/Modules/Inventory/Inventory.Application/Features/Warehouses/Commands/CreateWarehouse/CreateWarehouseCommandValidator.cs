using FluentValidation;

namespace Inventory.Application.Features.Warehouses.Commands.CreateWarehouse;

public class CreateWarehouseCommandValidator : AbstractValidator<CreateWarehouseCommand>
{
    public CreateWarehouseCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().MaximumLength(20);
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Description).MaximumLength(500).When(c => c.Description != null);
        RuleFor(c => c.City).MaximumLength(100).When(c => c.City != null);
        RuleFor(c => c.District).MaximumLength(100).When(c => c.District != null);
        RuleFor(c => c.AddressLine).MaximumLength(500).When(c => c.AddressLine != null);
        RuleFor(c => c.PostalCode).MaximumLength(10).When(c => c.PostalCode != null);
        RuleFor(c => c.ManagerName).MaximumLength(150).When(c => c.ManagerName != null);
        RuleFor(c => c.Phone).MaximumLength(50).When(c => c.Phone != null);
        RuleFor(c => c.Latitude).InclusiveBetween(-90m, 90m).When(c => c.Latitude.HasValue);
        RuleFor(c => c.Longitude).InclusiveBetween(-180m, 180m).When(c => c.Longitude.HasValue);
        RuleFor(c => c).Must(c => c.Latitude.HasValue == c.Longitude.HasValue)
            .WithMessage("Enlem ve boylam birlikte girilmelidir.");
    }
}
