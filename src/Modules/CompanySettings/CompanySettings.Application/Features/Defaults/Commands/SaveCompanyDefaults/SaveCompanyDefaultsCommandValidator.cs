using BuildingBlocks.Domain.Common;
using CompanySettings.Domain.Entities;
using FluentValidation;

namespace CompanySettings.Application.Features.Defaults.Commands.SaveCompanyDefaults;

public class SaveCompanyDefaultsCommandValidator : AbstractValidator<SaveCompanyDefaultsCommand>
{
    public SaveCompanyDefaultsCommandValidator()
    {
        RuleFor(c => c.DefaultVatRate).InclusiveBetween(0, 100);
        RuleFor(c => c.DefaultUnitCode)
            .NotEmpty()
            .Matches("^[A-Za-z0-9]{1,10}$")
            .WithMessage("Varsayılan birim kodu 1-10 harf ya da rakamdan oluşmalı.");
        RuleFor(c => c.DefaultCurrency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.DefaultInvoiceScenario).IsInEnum();
        RuleFor(c => c.DefaultSalesDueDays).InclusiveBetween(0, CompanyDefaults.MaxDueDays);
    }
}
