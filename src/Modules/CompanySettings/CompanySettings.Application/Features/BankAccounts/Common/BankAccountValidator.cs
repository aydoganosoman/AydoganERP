using BuildingBlocks.Application.Common.Validation;
using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace CompanySettings.Application.Features.BankAccounts.Common;

public abstract class BankAccountValidator<T> : AbstractValidator<T>
    where T : IBankAccountDetails
{
    protected BankAccountValidator()
    {
        RuleFor(c => c.BankName).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Iban).Must(Iban.IsValid).WithMessage("IBAN geçerli değil.");
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.BranchName).MaximumLength(150);
        RuleFor(c => c.AccountNo).MaximumLength(50);
        RuleFor(c => c.AccountName).MaximumLength(150);
        RuleFor(c => c.SwiftCode).Matches("^[A-Za-z0-9]{8}([A-Za-z0-9]{3})?$").When(c => !string.IsNullOrEmpty(c.SwiftCode))
            .WithMessage("SWIFT kodu 8 ya da 11 harf ve rakamdan oluşmalı.");
    }
}
