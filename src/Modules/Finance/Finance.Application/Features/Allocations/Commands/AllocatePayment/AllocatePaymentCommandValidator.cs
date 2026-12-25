using FluentValidation;

namespace Finance.Application.Features.Allocations.Commands.AllocatePayment;

public sealed class AllocatePaymentCommandValidator : AbstractValidator<AllocatePaymentCommand>
{
    public AllocatePaymentCommandValidator()
    {
        RuleFor(c => c.TransactionId).NotEmpty();
        RuleFor(c => c.Items).NotEmpty().WithMessage("En az bir fatura kapama satırı girilmelidir.");
        RuleForEach(c => c.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.InvoiceId).NotEmpty();
            item.RuleFor(i => i.Amount).GreaterThan(0);
        });
    }
}
