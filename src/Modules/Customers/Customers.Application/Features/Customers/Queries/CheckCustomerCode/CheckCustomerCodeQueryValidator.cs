using FluentValidation;

namespace Customers.Application.Features.Customers.Queries.CheckCustomerCode;

public class CheckCustomerCodeQueryValidator : AbstractValidator<CheckCustomerCodeQuery>
{
    public CheckCustomerCodeQueryValidator()
    {
        RuleFor(q => q.Code).NotEmpty().MaximumLength(50);
    }
}
