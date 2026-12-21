using FluentValidation;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Groups.Commands.UpdateGroup;

public class UpdateGroupCommandValidator : AbstractValidator<UpdateGroupCommand>
{
    public UpdateGroupCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}
