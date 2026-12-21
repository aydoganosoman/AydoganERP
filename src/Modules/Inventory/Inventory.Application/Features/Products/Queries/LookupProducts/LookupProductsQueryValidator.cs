using FluentValidation;

namespace Inventory.Application.Features.Products.Queries.LookupProducts;

public class LookupProductsQueryValidator : AbstractValidator<LookupProductsQuery>
{
    public LookupProductsQueryValidator()
    {
        RuleFor(q => q.Search).MaximumLength(100);
    }
}
