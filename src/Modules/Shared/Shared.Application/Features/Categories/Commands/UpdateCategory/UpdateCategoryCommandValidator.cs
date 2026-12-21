using FluentValidation;

namespace Shared.Application.Features.Categories.Commands.UpdateCategory;

public class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.ParentId).NotEqual(c => c.Id).WithMessage("Kategori kendi üst kategorisi olamaz.");
    }
}
