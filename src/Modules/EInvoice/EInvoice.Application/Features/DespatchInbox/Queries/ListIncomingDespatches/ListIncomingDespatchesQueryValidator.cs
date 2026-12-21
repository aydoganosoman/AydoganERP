using FluentValidation;

namespace EInvoice.Application.Features.DespatchInbox.Queries.ListIncomingDespatches;

public class ListIncomingDespatchesQueryValidator : AbstractValidator<ListIncomingDespatchesQuery>
{
    public ListIncomingDespatchesQueryValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}
