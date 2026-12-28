using FluentValidation;

namespace Customers.Application.Features.Customers.Queries.GetNextCustomerCode;

public class GetNextCustomerCodeQueryValidator : AbstractValidator<GetNextCustomerCodeQuery>
{
    public GetNextCustomerCodeQueryValidator()
    {
        RuleFor(q => q.Prefix)
            .Matches("^[A-Za-z0-9\\-_./]{1,20}$")
            .When(q => !string.IsNullOrWhiteSpace(q.Prefix));
    }
}
