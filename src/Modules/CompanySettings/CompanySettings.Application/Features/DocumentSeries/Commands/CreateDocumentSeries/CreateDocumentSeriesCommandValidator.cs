using CompanySettings.Application.Features.DocumentSeries.Common;
using FluentValidation;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.CreateDocumentSeries;

public class CreateDocumentSeriesCommandValidator : DocumentSeriesValidator<CreateDocumentSeriesCommand>
{
    public CreateDocumentSeriesCommandValidator()
    {
        RuleFor(c => c.DocumentType).IsInEnum();
        ValidatePrefix(c => c.Prefix);
    }
}
