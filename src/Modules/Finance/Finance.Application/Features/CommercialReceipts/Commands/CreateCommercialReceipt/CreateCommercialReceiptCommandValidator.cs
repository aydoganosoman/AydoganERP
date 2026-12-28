using FluentValidation;

namespace Finance.Application.Features.CommercialReceipts.Commands.CreateCommercialReceipt;

public sealed class CreateCommercialReceiptCommandValidator : AbstractValidator<CreateCommercialReceiptCommand>
{
    public CreateCommercialReceiptCommandValidator()
    {
        RuleFor(x => x.ReceiptType).IsInEnum();
        RuleFor(x => x.Channel).IsInEnum();
        RuleFor(x => x.PriceMode).IsInEnum().When(x => x.PriceMode.HasValue);
        RuleFor(x => x.ExchangeRate).GreaterThan(0m);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ReceiptNumber).MaximumLength(32);
        RuleFor(x => x.ExternalDocumentNumber).MaximumLength(64);
        RuleFor(x => x.RoundingAmount).InclusiveBetween(-1m, 1m);
        RuleFor(x => x.ReceiptDiscountRate).InclusiveBetween(0m, 100m).When(x => x.ReceiptDiscountRate.HasValue);
        RuleFor(x => x.ReceiptDiscountAmount).GreaterThanOrEqualTo(0m).When(x => x.ReceiptDiscountAmount.HasValue);

        RuleFor(x => x.Lines)
            .NotEmpty()
            .When(x => x.PostImmediately)
            .WithMessage("Fişi hemen onaylamak için en az bir kalem girilmelidir.");

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0m);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0m);
            line.RuleFor(l => l.VatRate).InclusiveBetween(0m, 100m);
            line.RuleFor(l => l.DiscountRate).InclusiveBetween(0m, 100m);
        });

        RuleForEach(x => x.Payments).ChildRules(payment =>
        {
            payment.RuleFor(p => p.AccountId).NotEmpty();
            payment.RuleFor(p => p.PaymentChannel).IsInEnum();
            payment.RuleFor(p => p.Amount).GreaterThan(0m);
        });
    }
}
