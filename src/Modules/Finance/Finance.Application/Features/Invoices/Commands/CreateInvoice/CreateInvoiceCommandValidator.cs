using Finance.Application.Features.Invoices.Common;
using FluentValidation;

namespace Finance.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandValidator : InvoiceInputValidator<CreateInvoiceCommand>
{
    public CreateInvoiceCommandValidator()
    {
        RuleFor(c => c.InvoiceType).IsInEnum();
    }
}
