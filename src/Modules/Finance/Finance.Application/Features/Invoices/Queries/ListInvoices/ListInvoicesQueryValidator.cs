using Finance.Application.Features.Invoices.Common;
using FluentValidation;

namespace Finance.Application.Features.Invoices.Queries.ListInvoices;

public class ListInvoicesQueryValidator : AbstractValidator<ListInvoicesQuery>
{
    public ListInvoicesQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Filter).SetValidator(new InvoiceListFilterValidator());
    }
}
