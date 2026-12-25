using FluentValidation;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Companies.Commands.SaveEInvoiceSettings;

public class SaveEInvoiceSettingsCommandValidator : AbstractValidator<SaveEInvoiceSettingsCommand>
{
    public SaveEInvoiceSettingsCommandValidator()
    {
        RuleFor(c => c.Provider).IsInEnum();
        RuleFor(c => c.Username).NotEmpty().When(c => c.Provider != EInvoiceProvider.AydoganGateway);
        RuleFor(c => c.Username).MaximumLength(150);
        RuleFor(c => c.Password).MaximumLength(200);
        RuleFor(c => c.ConnectorGuid).MaximumLength(100);
    }
}
