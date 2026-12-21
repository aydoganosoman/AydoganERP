using FluentValidation;

namespace EInvoice.Application.Features.Submissions.Queries.ListSubmissions;

public class ListSubmissionsQueryValidator : AbstractValidator<ListSubmissionsQuery>
{
    public ListSubmissionsQueryValidator()
    {
        RuleForEach(q => q.Statuses).IsInEnum();
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From).When(q => q.From.HasValue && q.To.HasValue)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
    }
}
