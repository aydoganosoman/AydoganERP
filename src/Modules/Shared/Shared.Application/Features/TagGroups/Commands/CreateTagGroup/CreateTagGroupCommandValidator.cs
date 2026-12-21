using FluentValidation;
using Shared.Domain.Entities;

namespace Shared.Application.Features.TagGroups.Commands.CreateTagGroup;

public class CreateTagGroupCommandValidator : AbstractValidator<CreateTagGroupCommand>
{
    public CreateTagGroupCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}
