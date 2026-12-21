using FluentValidation;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Commands.SetTenantFeature;

public class SetTenantFeatureCommandValidator : AbstractValidator<SetTenantFeatureCommand>
{
    public SetTenantFeatureCommandValidator()
    {
        RuleFor(c => c.FeatureKey)
            .NotEmpty()
            .Must(FeatureCatalog.IsKnown)
            .WithMessage("Bilinmeyen modül/özellik anahtarı.");
    }
}
