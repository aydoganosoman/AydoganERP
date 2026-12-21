using FluentValidation;

namespace Shared.Application.Features.Tags.Commands.CreateTag;

public class CreateTagCommandValidator : AbstractValidator<CreateTagCommand>
{
    public CreateTagCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.TagGroupId).NotEmpty();
        RuleFor(c => c.Color).Matches("^#[0-9A-Fa-f]{6}$").When(c => c.Color != null)
            .WithMessage("Renk geçerli bir hex renk olmalı (#RRGGBB).");
    }
}
