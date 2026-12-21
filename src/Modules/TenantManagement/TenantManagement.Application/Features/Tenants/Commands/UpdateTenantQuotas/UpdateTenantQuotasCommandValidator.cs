using FluentValidation;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantQuotas;

public class UpdateTenantQuotasCommandValidator : AbstractValidator<UpdateTenantQuotasCommand>
{
    public UpdateTenantQuotasCommandValidator()
    {
        RuleFor(c => c.UserLimitOverride).InclusiveBetween(0, 100000).When(c => c.UserLimitOverride.HasValue);
        RuleFor(c => c.CompanyLimitOverride).InclusiveBetween(0, 10000).When(c => c.CompanyLimitOverride.HasValue);
        RuleFor(c => c.StorageQuotaMbOverride).InclusiveBetween(0, 10_000_000).When(c => c.StorageQuotaMbOverride.HasValue);
        RuleFor(c => c.MonthlyEInvoiceLimitOverride).InclusiveBetween(0, 10_000_000).When(c => c.MonthlyEInvoiceLimitOverride.HasValue);
    }
}
