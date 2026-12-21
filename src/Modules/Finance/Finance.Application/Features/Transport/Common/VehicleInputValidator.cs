using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.Transport.Common;

public abstract class VehicleInputValidator<T> : AbstractValidator<T>
    where T : IVehicleInput
{
    protected VehicleInputValidator()
    {
        RuleFor(c => c.PlateNumber)
            .NotEmpty()
            .Must(p => Plate.Normalize(p) is { Length: <= 20 })
            .WithMessage("Plaka en fazla 20 karakter olabilir.");
        RuleFor(c => c.Kind).IsInEnum();
    }
}
