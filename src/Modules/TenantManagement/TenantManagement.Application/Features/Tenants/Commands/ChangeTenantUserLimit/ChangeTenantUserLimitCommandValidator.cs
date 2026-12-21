using FluentValidation;

namespace TenantManagement.Application.Features.Tenants.Commands.ChangeTenantUserLimit;

public class ChangeTenantUserLimitCommandValidator : AbstractValidator<ChangeTenantUserLimitCommand>
{
    public ChangeTenantUserLimitCommandValidator()
    {
        RuleFor(c => c.Limit).InclusiveBetween(0, 100000).When(c => c.Limit.HasValue);
    }
}
