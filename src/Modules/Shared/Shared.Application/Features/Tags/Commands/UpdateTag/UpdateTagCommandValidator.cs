using FluentValidation;

namespace Shared.Application.Features.Tags.Commands.UpdateTag;

public class UpdateTagCommandValidator : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Color).Matches("^#[0-9A-Fa-f]{6}$").When(c => c.Color != null)
            .WithMessage("Renk geçerli bir hex renk olmalı (#RRGGBB).");
    }
}
