using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace Finance.Application.Features.Invoices.Common;

public class InvoiceListFilterValidator : AbstractValidator<InvoiceListFilter>
{
    public InvoiceListFilterValidator()
    {
        RuleFor(f => f.Q).MaximumLength(100);
        RuleFor(f => f.InvoiceType).IsInEnum();
        RuleFor(f => f.Status).IsInEnum();
        RuleFor(f => f.EDocumentStatus).IsInEnum();
        RuleFor(f => f.DocumentType).IsInEnum();
        RuleFor(f => f.Scenario).IsInEnum();
        RuleFor(f => f.Kind).IsInEnum();
        RuleFor(f => f.Currency).Must(CurrencyCodes.IsValid).When(f => !string.IsNullOrWhiteSpace(f.Currency))
            .WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(f => f.To).GreaterThanOrEqualTo(f => f.From).When(f => f.From.HasValue && f.To.HasValue)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
        RuleFor(f => f.TagIds).Must(t => t == null || t.Count <= 50).WithMessage("En fazla 50 etiketle filtrelenebilir.");
        RuleFor(f => f.MaxTotal).GreaterThanOrEqualTo(f => f.MinTotal).When(f => f.MinTotal.HasValue && f.MaxTotal.HasValue)
            .WithMessage("En yüksek tutar en düşükten küçük olamaz.");
    }
}
