using FluentValidation;

namespace Finance.Application.Features.CommercialReceipts.Commands.CancelCommercialReceipt;

public sealed class CancelCommercialReceiptCommandValidator : AbstractValidator<CancelCommercialReceiptCommand>
{
    public CancelCommercialReceiptCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}
