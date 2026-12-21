using Finance.Application.Features.Classification.Common;
using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.Classification.Commands.ClassifyDocuments;

public class ClassifyDocumentsCommandValidator : AbstractValidator<ClassifyDocumentsCommand>
{
    public ClassifyDocumentsCommandValidator()
    {
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Ids).NotEmpty().WithMessage("Sınıflandırılacak belge seçin.");
        RuleFor(c => c.Ids)
            .Must(ids => ids == null || ids.Distinct().Count() <= Classifications.MaxBulk)
            .WithMessage($"Bir seferde en fazla {Classifications.MaxBulk} belge sınıflandırılabilir.");
        RuleFor(c => c)
            .Must(c => c.SetCategory || c.SetFolder || c.AddTagIds is { Count: > 0 } || c.RemoveTagIds is { Count: > 0 })
            .WithName("Ids")
            .WithMessage("Değiştirilecek bir sınıflandırma seçin.");
        RuleFor(c => c.AddTagIds)
            .Must(t => t == null || t.Distinct().Count() <= DocumentClassification.MaxTags)
            .WithMessage($"Bir belgeye en fazla {DocumentClassification.MaxTags} etiket eklenebilir.");
    }
}
