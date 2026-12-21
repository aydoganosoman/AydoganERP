using FluentValidation;

namespace TenantManagement.Application.Features.Tenants.Commands.GrantTenantAdmin;

public class GrantTenantAdminCommandValidator : AbstractValidator<GrantTenantAdminCommand>
{
    public GrantTenantAdminCommandValidator()
    {
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(150);
    }
}
