using FluentValidation;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;

public sealed class UpdateNavigationCatalogCommandValidator : AbstractValidator<UpdateNavigationCatalogCommand>
{
    public UpdateNavigationCatalogCommandValidator()
    {
        RuleFor(c => c.Groups).NotEmpty();
        RuleFor(c => c.Modules).NotNull();

        RuleForEach(c => c.Groups).ChildRules(group =>
        {
            group.RuleFor(g => g.Key).NotEmpty().MaximumLength(NavigationKeys.MaxKeyLength);
            group.RuleFor(g => g.Name).NotEmpty().MaximumLength(NavigationKeys.MaxNameLength);
            group.RuleFor(g => g.Icon).MaximumLength(NavigationKeys.MaxIconLength);
        });

        RuleForEach(c => c.Modules).ChildRules(module =>
        {
            module.RuleFor(m => m.Key).NotEmpty().MaximumLength(NavigationKeys.MaxKeyLength);
            module.RuleFor(m => m.GroupKey).NotEmpty().MaximumLength(NavigationKeys.MaxKeyLength);
            module.RuleFor(m => m.Name).NotEmpty().MaximumLength(NavigationKeys.MaxNameLength);
            module.RuleFor(m => m.Route).MaximumLength(NavigationKeys.MaxRouteLength);
            module.RuleFor(m => m.Icon).MaximumLength(NavigationKeys.MaxIconLength);
            module.RuleFor(m => m.RequiredFeatureKey).MaximumLength(NavigationKeys.MaxFeatureKeyLength);
            module.RuleFor(m => m.RequiredPermission).MaximumLength(NavigationKeys.MaxPermissionLength);
        });
    }
}
