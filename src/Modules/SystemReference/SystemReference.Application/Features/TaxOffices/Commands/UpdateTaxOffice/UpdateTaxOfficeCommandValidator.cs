using FluentValidation;

namespace SystemReference.Application.Features.TaxOffices.Commands.UpdateTaxOffice;

public sealed class UpdateTaxOfficeCommandValidator : AbstractValidator<UpdateTaxOfficeCommand>
{
    public UpdateTaxOfficeCommandValidator()
    {
        RuleFor(c => c.Code).NotEmpty().Matches("^[0-9]{6}$").WithMessage("Vergi dairesi kodu 6 haneli olmalıdır.");
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.CityPlateCode).NotEmpty().Matches("^[0-9]{1,2}$").WithMessage("İl plaka kodu geçersiz.");
        RuleFor(c => c.CityName).MaximumLength(100).When(c => c.CityName != null);
    }
}
