using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.CommercialReceipts.Commands.ConvertReceiptsToInvoice;

public sealed class ConvertReceiptsToInvoiceCommandValidator : AbstractValidator<ConvertReceiptsToInvoiceCommand>
{
    public ConvertReceiptsToInvoiceCommandValidator()
    {
        RuleFor(x => x.ReceiptIds)
            .NotEmpty()
            .Must(ids => ids.Count <= CommercialReceiptInvoicing.MaxReceipts)
            .WithMessage($"Bir faturaya en fazla {CommercialReceiptInvoicing.MaxReceipts} fiş bağlanabilir.");
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x.Scenario).IsInEnum().When(x => x.Scenario.HasValue);
    }
}
