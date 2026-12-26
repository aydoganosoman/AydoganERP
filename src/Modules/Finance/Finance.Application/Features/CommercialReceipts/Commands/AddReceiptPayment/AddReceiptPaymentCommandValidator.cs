using FluentValidation;

namespace Finance.Application.Features.CommercialReceipts.Commands.AddReceiptPayment;

public sealed class AddReceiptPaymentCommandValidator : AbstractValidator<AddReceiptPaymentCommand>
{
    public AddReceiptPaymentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Payments).NotEmpty();
        RuleForEach(x => x.Payments).ChildRules(payment =>
        {
            payment.RuleFor(p => p.AccountId).NotEmpty();
            payment.RuleFor(p => p.PaymentChannel).IsInEnum();
            payment.RuleFor(p => p.Amount).GreaterThan(0m);
        });
    }
}
