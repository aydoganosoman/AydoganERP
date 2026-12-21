using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Features.Despatches.Commands.InvoiceDespatches;

public class InvoiceDespatchesCommandValidator : AbstractValidator<InvoiceDespatchesCommand>
{
    public InvoiceDespatchesCommandValidator()
    {
        RuleFor(c => c.Ids).NotEmpty().WithMessage("Faturalandırılacak irsaliye seçin.");
        RuleFor(c => c.Ids)
            .Must(ids => ids is null || ids.Count <= DespatchInvoicing.MaxDespatches)
            .WithMessage($"Bir faturaya en fazla {DespatchInvoicing.MaxDespatches} irsaliye bağlanabilir.");
    }
}
