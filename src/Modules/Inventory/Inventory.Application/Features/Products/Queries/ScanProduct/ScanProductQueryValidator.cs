using FluentValidation;

namespace Inventory.Application.Features.Products.Queries.ScanProduct;

public class ScanProductQueryValidator : AbstractValidator<ScanProductQuery>
{
    public ScanProductQueryValidator()
    {
        RuleFor(q => q.Code).NotEmpty().MaximumLength(100);
    }
}
