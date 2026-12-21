using FluentValidation;

namespace TenantManagement.Application.Features.Tenants.Queries.ListTenants;

public class ListTenantsQueryValidator : AbstractValidator<ListTenantsQuery>
{
    public ListTenantsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(150);
        RuleFor(q => q.ExpiringWithinDays).InclusiveBetween(1, 365).When(q => q.ExpiringWithinDays.HasValue);
    }
}
