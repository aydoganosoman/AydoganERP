using FluentValidation;

namespace TenantManagement.Application.Features.Tenants.Commands.UpdateTenantLicense;

public class UpdateTenantLicenseCommandValidator : AbstractValidator<UpdateTenantLicenseCommand>
{
    public UpdateTenantLicenseCommandValidator()
    {
        RuleFor(c => c.LicenseStatus).IsInEnum();
        RuleFor(c => c.GracePeriodDays).InclusiveBetween(0, 90);
        RuleFor(c => c.LicenseEndsAt)
            .GreaterThanOrEqualTo(c => c.LicenseStartsAt!.Value)
            .When(c => c.LicenseStartsAt.HasValue && c.LicenseEndsAt.HasValue)
            .WithMessage("Lisans bitiş tarihi başlangıç tarihinden önce olamaz.");
    }
}
