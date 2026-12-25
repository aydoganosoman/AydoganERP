using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.CollectCheckNote;

public sealed class CollectCheckNoteCommandValidator : AbstractValidator<CollectCheckNoteCommand>
{
    public CollectCheckNoteCommandValidator()
    {
        RuleFor(c => c.CheckNoteId).NotEmpty();
        RuleFor(c => c.BankAccountId).NotEmpty();
        RuleFor(c => c.EventDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
