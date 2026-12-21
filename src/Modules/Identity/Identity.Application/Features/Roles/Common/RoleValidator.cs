using FluentValidation;
using Identity.Application.Common;

namespace Identity.Application.Features.Roles.Common;

public abstract class RoleValidator<T> : AbstractValidator<T>
{
    protected void ValidateRole(Func<T, string> name, Func<T, IReadOnlyList<string>> permissions)
    {
        RuleFor(c => name(c)).NotEmpty().MaximumLength(100).OverridePropertyName("Name")
            .Must(n => !string.Equals(n?.Trim(), AccessGuard.TenantAdminRole, StringComparison.OrdinalIgnoreCase))
            .WithMessage("Bu rol adı ayrılmış.");
        RuleFor(c => permissions(c)).NotEmpty().OverridePropertyName("Permissions");
    }
}
