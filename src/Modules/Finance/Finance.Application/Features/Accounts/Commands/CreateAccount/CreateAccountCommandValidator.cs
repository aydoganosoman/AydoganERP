using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.Accounts.Commands.CreateAccount;

public sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.AccountType).IsInEnum();
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.Code).MaximumLength(30);
        RuleFor(c => c.Description).MaximumLength(500);
        RuleFor(c => c.BankCode).MaximumLength(10);
        RuleFor(c => c.AcquirerId).MaximumLength(16);
        RuleFor(c => c.TerminalSlotIndex).GreaterThanOrEqualTo(1).When(c => c.TerminalSlotIndex.HasValue);
        RuleFor(c => c.CommissionRate).InclusiveBetween(0, 100).When(c => c.CommissionRate.HasValue);
        RuleFor(c => c.SettlementDays).InclusiveBetween(0, 365).When(c => c.SettlementDays.HasValue);
    }
}
