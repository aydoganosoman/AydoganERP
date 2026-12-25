using EInvoice.Abstractions;
using FluentValidation;
using EInvoice.Abstractions.Enums;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.AnswerIncomingInvoice;

public class AnswerIncomingInvoiceCommandValidator : AbstractValidator<AnswerIncomingInvoiceCommand>
{
    public AnswerIncomingInvoiceCommandValidator()
    {
        RuleFor(c => c.Answer).IsInEnum();
        RuleFor(c => c.Reason).NotEmpty().When(c => c.Answer == InboxAnswer.Reject)
            .WithMessage("Ret için bir gerekçe gerekli.");
        RuleFor(c => c.Reason).MaximumLength(500);
    }
}
