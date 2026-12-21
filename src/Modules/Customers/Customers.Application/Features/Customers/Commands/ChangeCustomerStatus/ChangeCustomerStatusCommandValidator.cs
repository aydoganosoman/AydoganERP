using FluentValidation;

namespace Customers.Application.Features.Customers.Commands.ChangeCustomerStatus;

public class ChangeCustomerStatusCommandValidator : AbstractValidator<ChangeCustomerStatusCommand>
{
    public ChangeCustomerStatusCommandValidator()
    {
        RuleFor(c => c.Status).IsInEnum();
    }
}
