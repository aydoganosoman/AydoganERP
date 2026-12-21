using FluentValidation;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.CreateTenant;

public class CreateTenantCommandValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Subdomain)
            .NotEmpty()
            .Matches("^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$")
            .WithMessage("Alt alan adı yalnızca küçük harf, rakam ve tire içerebilir; tireyle başlayamaz ya da bitemez.");
        RuleFor(c => c.CustomDomain).MaximumLength(150);
        RuleFor(c => c.Plan)
            .Must(plan => TenantPlans.All.Contains(plan))
            .WithMessage($"Plan şunlardan biri olmalı: {string.Join(", ", TenantPlans.All)}.");
        RuleFor(c => c.AdminEmail).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(c => c.GracePeriodDays).InclusiveBetween(0, 90).When(c => c.GracePeriodDays.HasValue);
        When(c => c.Billing is not null, () =>
        {
            RuleFor(c => c.Billing!.LegalTitle).NotEmpty().MaximumLength(250);
            RuleFor(c => c.Billing!.TaxNumber)
                .Matches("^[0-9]{10,11}$")
                .When(c => !string.IsNullOrWhiteSpace(c.Billing!.TaxNumber))
                .WithMessage("Vergi numarası 10 haneli VKN veya 11 haneli TCKN olmalıdır.");
            RuleFor(c => c.Billing!.BillingEmail)
                .EmailAddress().MaximumLength(150)
                .When(c => !string.IsNullOrWhiteSpace(c.Billing!.BillingEmail));
        });
    }
}
