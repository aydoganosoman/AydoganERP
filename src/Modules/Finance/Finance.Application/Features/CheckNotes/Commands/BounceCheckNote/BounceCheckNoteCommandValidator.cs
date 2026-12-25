using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.BounceCheckNote;

public sealed class BounceCheckNoteCommandValidator : AbstractValidator<BounceCheckNoteCommand>
{
    public BounceCheckNoteCommandValidator()
    {
        RuleFor(c => c.CheckNoteId).NotEmpty();
        RuleFor(c => c.EventDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
