using FluentValidation;

namespace Finance.Application.Features.CommercialReceipts.Commands.UpdateCommercialReceipt;

public sealed class UpdateCommercialReceiptCommandValidator : AbstractValidator<UpdateCommercialReceiptCommand>
{
    public UpdateCommercialReceiptCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Channel).IsInEnum();
        RuleFor(x => x.PriceMode).IsInEnum().When(x => x.PriceMode.HasValue);
        RuleFor(x => x.ExchangeRate).GreaterThan(0m);
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
        RuleFor(x => x.ReceiptNumber).MaximumLength(32);
        RuleFor(x => x.ExternalDocumentNumber).MaximumLength(64);
        RuleFor(x => x.RoundingAmount).InclusiveBetween(-1m, 1m);
        RuleFor(x => x.ReceiptDiscountRate).InclusiveBetween(0m, 100m).When(x => x.ReceiptDiscountRate.HasValue);
        RuleFor(x => x.ReceiptDiscountAmount).GreaterThanOrEqualTo(0m).When(x => x.ReceiptDiscountAmount.HasValue);

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0m);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0m);
            line.RuleFor(l => l.VatRate).InclusiveBetween(0m, 100m);
            line.RuleFor(l => l.DiscountRate).InclusiveBetween(0m, 100m);
        });
    }
}
