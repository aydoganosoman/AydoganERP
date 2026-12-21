using FluentValidation;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.ChangeTenantPlan;

public class ChangeTenantPlanCommandValidator : AbstractValidator<ChangeTenantPlanCommand>
{
    public ChangeTenantPlanCommandValidator()
    {
        RuleFor(c => c.Plan)
            .NotEmpty()
            .Must(plan => TenantPlans.All.Contains(plan))
            .WithMessage($"Plan şunlardan biri olmalı: {string.Join(", ", TenantPlans.All)}.");
    }
}
