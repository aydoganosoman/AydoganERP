using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.DepositCheckNote;

public sealed class DepositCheckNoteCommandValidator : AbstractValidator<DepositCheckNoteCommand>
{
    public DepositCheckNoteCommandValidator()
    {
        RuleFor(c => c.CheckNoteId).NotEmpty();
        RuleFor(c => c.BankAccountId).NotEmpty();
        RuleFor(c => c.EventDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
