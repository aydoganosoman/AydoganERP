using FluentValidation;

namespace TenantManagement.Application.Features.Companies.Commands.SaveEInvoiceSettings;

public class SaveEInvoiceSettingsCommandValidator : AbstractValidator<SaveEInvoiceSettingsCommand>
{
    public SaveEInvoiceSettingsCommandValidator()
    {
        RuleFor(c => c.Provider).IsInEnum();
        RuleFor(c => c.Username).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Password).MaximumLength(200);
        RuleFor(c => c.ConnectorGuid).MaximumLength(100);
    }
}
