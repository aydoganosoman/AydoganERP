using FluentValidation;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Brands.Commands.UpdateBrand;

public sealed class UpdateBrandCommandValidator : AbstractValidator<UpdateBrandCommand>
{
    public UpdateBrandCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Brand.MaxNameLength);
        RuleFor(x => x.Code).MaximumLength(Brand.MaxCodeLength);
    }
}
