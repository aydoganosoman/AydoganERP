using FluentValidation;

namespace Finance.Application.Features.CheckNotes.Commands.EndorseCheckNote;

public sealed class EndorseCheckNoteCommandValidator : AbstractValidator<EndorseCheckNoteCommand>
{
    public EndorseCheckNoteCommandValidator()
    {
        RuleFor(c => c.CheckNoteId).NotEmpty();
        RuleFor(c => c.TargetCustomerId).NotEmpty();
        RuleFor(c => c.EventDate).NotEmpty();
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}
