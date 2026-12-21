using FluentValidation;

namespace CompanySettings.Application.Features.DocumentSeries.Commands.SetNextDocumentNumber;

public class SetNextDocumentNumberCommandValidator : AbstractValidator<SetNextDocumentNumberCommand>
{
    public SetNextDocumentNumberCommandValidator()
    {
        RuleFor(c => c.Year).InclusiveBetween(2000, 9999).WithMessage("Yıl dört haneli olmalı.");
        RuleFor(c => c.NextNumber).InclusiveBetween(1, 999_999_999).WithMessage("Numara 1 ile 999999999 arasında olmalı.");
    }
}
