using FluentValidation;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Commands.UpdateTenantNavigationOverrides;

public sealed class UpdateTenantNavigationOverridesCommandValidator
    : AbstractValidator<UpdateTenantNavigationOverridesCommand>
{
    public UpdateTenantNavigationOverridesCommandValidator()
    {
        RuleFor(c => c.TenantId).NotEmpty();
        RuleFor(c => c.Overrides).NotNull();

        RuleForEach(c => c.Overrides).ChildRules(ov =>
        {
            ov.RuleFor(o => o.ModuleKey).NotEmpty().MaximumLength(NavigationKeys.MaxKeyLength);
            ov.RuleFor(o => o.GroupKey).MaximumLength(NavigationKeys.MaxKeyLength);
        });
    }
}
