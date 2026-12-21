using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.Classification.Commands.SetInvoiceClassification;

public class SetInvoiceClassificationCommandValidator : AbstractValidator<SetInvoiceClassificationCommand>
{
    public SetInvoiceClassificationCommandValidator() =>
        RuleFor(c => c.TagIds)
            .Must(t => t == null || t.Distinct().Count() <= DocumentClassification.MaxTags)
            .WithMessage($"Bir belgeye en fazla {DocumentClassification.MaxTags} etiket eklenebilir.");
}
