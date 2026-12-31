using FluentValidation;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.UpdateSystemReportTemplate;

public sealed class UpdateSystemReportTemplateCommandValidator : AbstractValidator<UpdateSystemReportTemplateCommand>
{
    public UpdateSystemReportTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.TemplateJson).NotEmpty();
        RuleFor(x => x.SchemaVersion).GreaterThanOrEqualTo(1);
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x)
            .Must(x => !(x.IsDefaultForType && !x.IsActive))
            .WithMessage("Pasif bir sistem şablonu belge türü için varsayılan yapılamaz.");
    }
}
