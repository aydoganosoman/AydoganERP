using FluentValidation;

namespace TenantManagement.Application.Features.Companies.Commands.ChangeCompanyStatus;

public class ChangeCompanyStatusCommandValidator : AbstractValidator<ChangeCompanyStatusCommand>
{
    public ChangeCompanyStatusCommandValidator()
    {
        RuleFor(c => c.Status).IsInEnum();
    }
}
