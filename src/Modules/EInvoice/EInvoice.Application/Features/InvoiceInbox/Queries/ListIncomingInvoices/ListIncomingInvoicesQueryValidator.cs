using FluentValidation;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.ListIncomingInvoices;

public class ListIncomingInvoicesQueryValidator : AbstractValidator<ListIncomingInvoicesQuery>
{
    public ListIncomingInvoicesQueryValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}
