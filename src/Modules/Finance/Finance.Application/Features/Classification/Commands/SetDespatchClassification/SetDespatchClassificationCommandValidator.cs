using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.Classification.Commands.SetDespatchClassification;

public class SetDespatchClassificationCommandValidator : AbstractValidator<SetDespatchClassificationCommand>
{
    public SetDespatchClassificationCommandValidator() =>
        RuleFor(c => c.TagIds)
            .Must(t => t == null || t.Distinct().Count() <= DocumentClassification.MaxTags)
            .WithMessage($"Bir belgeye en fazla {DocumentClassification.MaxTags} etiket eklenebilir.");
}
