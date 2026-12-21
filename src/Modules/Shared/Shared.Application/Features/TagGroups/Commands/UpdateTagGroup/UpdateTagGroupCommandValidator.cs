using FluentValidation;
using Shared.Domain.Entities;

namespace Shared.Application.Features.TagGroups.Commands.UpdateTagGroup;

public class UpdateTagGroupCommandValidator : AbstractValidator<UpdateTagGroupCommand>
{
    public UpdateTagGroupCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}
