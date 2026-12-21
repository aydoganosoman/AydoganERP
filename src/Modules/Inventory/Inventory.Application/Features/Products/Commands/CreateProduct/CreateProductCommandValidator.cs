using FluentValidation;
using Inventory.Application.Features.Barcodes.Common;
using Inventory.Application.Features.Products.Common;

namespace Inventory.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        Include(new ProductFieldsValidator());
        RuleFor(c => c.Barcodes).MustFitTheirKind();
        RuleFor(c => c.Sku).NotEmpty().MaximumLength(50);
        RuleFor(c => c.StockQuantity).GreaterThanOrEqualTo(0);
        RuleForEach(c => c.SerialNumbers).MaximumLength(100);
    }
}
