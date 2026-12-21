using FluentValidation;

namespace EInvoice.Application.Features.Submissions.Commands.BulkSendInvoices;

public class BulkSendInvoicesCommandValidator : AbstractValidator<BulkSendInvoicesCommand>
{
    public const int MaxInvoices = 200;

    public BulkSendInvoicesCommandValidator()
    {
        RuleFor(c => c.InvoiceIds).NotEmpty().WithMessage("Gönderilecek fatura seçilmedi.");
        RuleFor(c => c.InvoiceIds.Count)
            .LessThanOrEqualTo(MaxInvoices)
            .WithMessage($"Tek seferde en fazla {MaxInvoices} fatura gönderilebilir.");
    }
}
