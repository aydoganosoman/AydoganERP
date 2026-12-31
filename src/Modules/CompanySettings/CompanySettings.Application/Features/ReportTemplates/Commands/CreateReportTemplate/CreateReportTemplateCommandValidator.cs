using FluentValidation;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.CreateReportTemplate;

public sealed class CreateReportTemplateCommandValidator : AbstractValidator<CreateReportTemplateCommand>
{
    public CreateReportTemplateCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Code).MaximumLength(64);
        RuleFor(x => x.TemplateJson).NotEmpty();
        RuleFor(x => x.SchemaVersion).GreaterThanOrEqualTo(1);
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x)
            .Must(x => !(x.IsDefault && !x.IsActive))
            .WithMessage("Pasif bir tasarım varsayılan yapılamaz.");
    }
}
