using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace TenantManagement.Application.Features.Companies.Common;

public abstract class CompanyDetailsValidator<T> : AbstractValidator<T>
    where T : ICompanyDetails
{
    protected CompanyDetailsValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(250);
        RuleFor(c => c.CompanyType).IsInEnum();
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.Capital).GreaterThanOrEqualTo(0);
        RuleFor(c => c.ShortName).MaximumLength(100);
        RuleFor(c => c.TradeRegisterNo).MaximumLength(50);
        RuleFor(c => c.TradeRegisterTitle).MaximumLength(250);
        RuleFor(c => c.MersisNo).MaximumLength(50);
        RuleFor(c => c.TapdkNo).MaximumLength(50);
        RuleFor(c => c.HeadquartersAddress).MaximumLength(500);
        RuleFor(c => c.TaxNumber).MaximumLength(20);
        RuleFor(c => c.TaxOffice).MaximumLength(100);
        RuleFor(c => c.Email).EmailAddress().MaximumLength(150).When(c => !string.IsNullOrEmpty(c.Email));
        RuleFor(c => c.Phone).MaximumLength(30);
        RuleFor(c => c.Fax).MaximumLength(30);
        RuleFor(c => c.Website).MaximumLength(250);
        RuleFor(c => c.AddressLine).MaximumLength(500);
    }
}
