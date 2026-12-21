using FluentValidation;

namespace Finance.Application.Features.Despatches.Queries.ListDespatches;

public class ListDespatchesQueryValidator : AbstractValidator<ListDespatchesQuery>
{
    public ListDespatchesQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.TagIds).Must(t => t == null || t.Count <= 50).WithMessage("En fazla 50 etiketle filtrelenebilir.");
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From).When(q => q.From.HasValue && q.To.HasValue)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
    }
}
