using FluentValidation;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Brands.Commands.CreateBrand;

public sealed class CreateBrandCommandValidator : AbstractValidator<CreateBrandCommand>
{
    public CreateBrandCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Brand.MaxNameLength);
        RuleFor(x => x.Code).MaximumLength(Brand.MaxCodeLength);
    }
}
