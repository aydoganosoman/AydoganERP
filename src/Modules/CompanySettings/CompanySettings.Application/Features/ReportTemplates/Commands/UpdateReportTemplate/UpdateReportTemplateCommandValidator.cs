using FluentValidation;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.UpdateReportTemplate;

public sealed class UpdateReportTemplateCommandValidator : AbstractValidator<UpdateReportTemplateCommand>
{
    public UpdateReportTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Code).MaximumLength(64);
        RuleFor(x => x.TemplateJson).NotEmpty();
        RuleFor(x => x.SchemaVersion).GreaterThanOrEqualTo(1);
    }
}
