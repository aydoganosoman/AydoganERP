using FluentValidation;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantProfile;

public class UpdateTenantProfileCommandValidator : AbstractValidator<UpdateTenantProfileCommand>
{
    public UpdateTenantProfileCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.CustomDomain).MaximumLength(150);
    }
}
