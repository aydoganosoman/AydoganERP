using FluentValidation;

namespace Finance.Application.Features.Invoices.Commands.IssueInvoice;

public class IssueInvoiceCommandValidator : AbstractValidator<IssueInvoiceCommand>
{
    public IssueInvoiceCommandValidator()
    {
        RuleFor(c => c.DocumentNumber).MaximumLength(50);
    }
}
