using FluentValidation;

namespace Inventory.Application.Features.Products.Queries.GetNextProductCode;

public sealed class GetNextProductCodeQueryValidator : AbstractValidator<GetNextProductCodeQuery>
{
    public GetNextProductCodeQueryValidator()
    {
        RuleFor(q => q.Prefix)
            .Matches("^[A-Za-z0-9\\-_./]{1,20}$")
            .When(q => !string.IsNullOrWhiteSpace(q.Prefix));
    }
}
