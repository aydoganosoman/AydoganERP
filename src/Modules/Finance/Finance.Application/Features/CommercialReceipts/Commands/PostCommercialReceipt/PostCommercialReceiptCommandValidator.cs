using FluentValidation;

namespace Finance.Application.Features.CommercialReceipts.Commands.PostCommercialReceipt;

public sealed class PostCommercialReceiptCommandValidator : AbstractValidator<PostCommercialReceiptCommand>
{
    public PostCommercialReceiptCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ReceiptNumber).MaximumLength(32);
        RuleForEach(x => x.Payments).ChildRules(payment =>
        {
            payment.RuleFor(p => p.AccountId).NotEmpty();
            payment.RuleFor(p => p.PaymentChannel).IsInEnum();
            payment.RuleFor(p => p.Amount).GreaterThan(0m);
        });
    }
}
