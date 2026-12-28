using FluentValidation;

namespace SystemReference.Application.Features.TaxOffices.Commands.SyncTaxOffices;

public sealed class SyncTaxOfficesCommandValidator : AbstractValidator<SyncTaxOfficesCommand>
{
    public SyncTaxOfficesCommandValidator()
    {
        RuleFor(c => c.Items)
            .NotNull()
            .Must(items => items is { Count: >= 1 and <= 1500 })
            .WithMessage("Senkronizasyon listesinde 1 ile 1500 arası vergi dairesi gönderilebilir.");

        RuleForEach(c => c.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Code).NotEmpty().Matches("^[0-9]{6}$");
            item.RuleFor(i => i.Name).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.CityPlateCode).NotEmpty().Matches("^[0-9]{1,2}$");
            item.RuleFor(i => i.CityName).MaximumLength(100).When(i => i.CityName != null);
        });
    }
}
