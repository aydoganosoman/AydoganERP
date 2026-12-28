using FluentValidation;

namespace CompanySettings.Application.Features.VatRates.Commands.UpdateVatRate;

public sealed class UpdateVatRateCommandValidator : AbstractValidator<UpdateVatRateCommand>
{
    public UpdateVatRateCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Code).NotEmpty().MaximumLength(20);
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Rate).InclusiveBetween(0m, 100m);
        RuleFor(c => c.OkcDepartmentNo).InclusiveBetween(1, 99).When(c => c.OkcDepartmentNo.HasValue);
        RuleFor(c => c).Must(c => !c.IsDefault || c.IsActive)
            .WithMessage("Pasif bir KDV oranı varsayılan yapılamaz.");
    }
}
