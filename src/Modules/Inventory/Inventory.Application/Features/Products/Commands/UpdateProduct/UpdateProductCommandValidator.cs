using FluentValidation;
using Inventory.Application.Features.Barcodes.Common;
using Inventory.Application.Features.Products.Common;

namespace Inventory.Application.Features.Products.Commands.UpdateProduct;

public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        Include(new ProductFieldsValidator());
        RuleFor(c => c.Barcodes).MustFitTheirKind();
    }
}
