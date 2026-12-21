using Finance.Application.Features.Invoices.Common;
using FluentValidation;

namespace Finance.Application.Features.Invoices.Queries.ExportInvoices;

public class ExportInvoicesQueryValidator : AbstractValidator<ExportInvoicesQuery>
{
    public ExportInvoicesQueryValidator() => RuleFor(q => q.Filter).SetValidator(new InvoiceListFilterValidator());
}
