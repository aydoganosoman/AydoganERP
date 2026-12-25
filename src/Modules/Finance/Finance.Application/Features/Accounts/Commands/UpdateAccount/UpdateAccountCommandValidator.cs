using FluentValidation;

namespace Finance.Application.Features.Accounts.Commands.UpdateAccount;

public sealed class UpdateAccountCommandValidator : AbstractValidator<UpdateAccountCommand>
{
    public UpdateAccountCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Code).MaximumLength(30);
        RuleFor(c => c.Description).MaximumLength(500);
        RuleFor(c => c.BankCode).MaximumLength(10);
        RuleFor(c => c.AcquirerId).MaximumLength(16);
        RuleFor(c => c.TerminalSlotIndex).GreaterThanOrEqualTo(1).When(c => c.TerminalSlotIndex.HasValue);
        RuleFor(c => c.CommissionRate).InclusiveBetween(0, 100).When(c => c.CommissionRate.HasValue);
        RuleFor(c => c.SettlementDays).InclusiveBetween(0, 365).When(c => c.SettlementDays.HasValue);
    }
}
