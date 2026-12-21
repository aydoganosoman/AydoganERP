using FluentValidation;

namespace Shared.Application.Features.Folders.Commands.UpdateFolder;

public class UpdateFolderCommandValidator : AbstractValidator<UpdateFolderCommand>
{
    public UpdateFolderCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.ParentId).NotEqual(c => c.Id).WithMessage("Klasör kendi üst klasörü olamaz.");
    }
}
