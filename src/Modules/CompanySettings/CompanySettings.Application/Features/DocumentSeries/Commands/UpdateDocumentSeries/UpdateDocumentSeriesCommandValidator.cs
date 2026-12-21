using CompanySettings.Application.Features.DocumentSeries.Common;
using FluentValidation;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.UpdateDocumentSeries;

public class UpdateDocumentSeriesCommandValidator : DocumentSeriesValidator<UpdateDocumentSeriesCommand>
{
    public UpdateDocumentSeriesCommandValidator()
    {
        ValidatePrefix(c => c.Prefix);
        RuleFor(c => c).Must(c => c.IsActive || !c.IsDefault).WithMessage("Pasif bir seri varsayılan olamaz.");
    }
}
