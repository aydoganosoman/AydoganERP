using FluentValidation;

namespace Customers.Application.Features.Customers.Queries.LookupCustomers;

public class LookupCustomersQueryValidator : AbstractValidator<LookupCustomersQuery>
{
    public LookupCustomersQueryValidator()
    {
        RuleFor(q => q.Q).MaximumLength(100);
        RuleFor(q => q.Type).IsInEnum();
    }
}
