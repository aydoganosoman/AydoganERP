using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;

public sealed class CreateOpeningBalanceCommandValidator : AbstractValidator<CreateOpeningBalanceCommand>
{
    public CreateOpeningBalanceCommandValidator()
    {
        RuleFor(c => c.CustomerId).NotEmpty();
        RuleFor(c => c.EntryDate).NotEmpty();
        RuleFor(c => c.Direction).IsInEnum();
        RuleFor(c => c.Amount).GreaterThan(0);
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.ExchangeRate).GreaterThan(0);
        RuleFor(c => c.DocumentNumber).MaximumLength(50);
        RuleFor(c => c.Description).MaximumLength(500);
    }
}
