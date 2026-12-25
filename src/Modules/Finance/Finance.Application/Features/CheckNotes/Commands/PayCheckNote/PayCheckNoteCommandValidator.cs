using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.PayCheckNote;

public sealed class PayCheckNoteCommandValidator : AbstractValidator<PayCheckNoteCommand>
{
    public PayCheckNoteCommandValidator()
    {
        RuleFor(c => c.CheckNoteId).NotEmpty();
        RuleFor(c => c.BankAccountId).NotEmpty();
        RuleFor(c => c.EventDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
