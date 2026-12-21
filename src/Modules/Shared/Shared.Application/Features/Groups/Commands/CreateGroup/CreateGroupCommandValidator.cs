using FluentValidation;
using Shared.Domain.Entities;

namespace Shared.Application.Features.Groups.Commands.CreateGroup;

public class CreateGroupCommandValidator : AbstractValidator<CreateGroupCommand>
{
    public CreateGroupCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.UsageArea).Must(UsageAreas.IsValid).WithMessage("Bilinmeyen kullanım yeri.");
    }
}
