using FluentValidation;

namespace EInvoice.Application.Features.DespatchInbox.Commands.SendReceiptAdvice;

public class SendReceiptAdviceCommandValidator : AbstractValidator<SendReceiptAdviceCommand>
{
    public SendReceiptAdviceCommandValidator()
    {
        RuleFor(c => c.DeliveredAt).NotEmpty();
        RuleFor(c => c.Note).MaximumLength(500);
        RuleFor(c => c.Lines).Must(lines => lines is null || lines.Select(l => l.LineId?.Trim()).Distinct().Count() == lines.Count)
            .WithMessage("Her satır bir kez yanıtlanabilir.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.LineId).NotEmpty().MaximumLength(50);
            line.RuleFor(l => l.ReceivedQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.RejectedQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.ShortQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.OversupplyQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.RejectReason).NotEmpty().When(l => l.RejectedQuantity > 0)
                .WithMessage("Ret için bir gerekçe gerekli.");
            line.RuleFor(l => l.RejectReason).MaximumLength(500);
        });
    }
}
