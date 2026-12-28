using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using FluentValidation;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Common;

/// <summary>Checks shape and lengths; GİB rules are checked by the invoice when it is issued.</summary>
public abstract class InvoiceInputValidator<T> : AbstractValidator<T> where T : IInvoiceInput
{
    protected InvoiceInputValidator()
    {
        RuleFor(c => c.InvoiceDate).NotEmpty();
        RuleFor(c => c.DocumentType).IsInEnum();
        RuleFor(c => c.Scenario).IsInEnum();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Currency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.ExchangeRate).GreaterThan(0);
        RuleFor(c => c.Notes).MaximumLength(2000);
        RuleFor(c => c.DocumentNumber).MaximumLength(50);
        RuleFor(c => c.ReturnInvoiceNumber).MaximumLength(50);
        RuleFor(c => c.PaymentIban)
            .Must(iban => Iban.Normalize(iban) is not { } value || Iban.IsValid(value))
            .WithMessage("Ödeme IBAN'ı geçerli değil.");
        RuleFor(c => c.InvoiceDiscountRate).InclusiveBetween(0, 100);
        RuleFor(c => c.InvoiceDiscountAmount).GreaterThanOrEqualTo(0);
        RuleFor(c => c.RoundingAmount).InclusiveBetween(-1, 1).WithMessage("Yuvarlama tutarı en fazla 1 olabilir.");
        RuleFor(c => c.PaymentMeansCode)
            .Must(code => string.IsNullOrWhiteSpace(code) || Invoice.IsPaymentMeansCode(code.Trim().ToUpperInvariant()))
            .WithMessage("Bilinmeyen ödeme şekli kodu.");
        RuleFor(c => c.PaymentNote).MaximumLength(500);
        RuleFor(c => c.OrderNumber).MaximumLength(50);
        RuleFor(c => c.IncotermsCode).MaximumLength(3);
        RuleFor(c => c.TransportModeCode).MaximumLength(2);
        RuleFor(c => c.DespatchReferences).Must(r => r is null || r.Count <= 50)
            .WithMessage("En fazla 50 irsaliye referansı girilebilir.");
        RuleForEach(c => c.DespatchReferences).ChildRules(reference =>
        {
            reference.RuleFor(r => r.Number).NotEmpty().MaximumLength(50);
            reference.RuleFor(r => r.Date).NotEmpty();
        });

        RuleFor(c => c.Party!.TaxNumber).Matches("^[0-9]{10,11}$")
            .When(c => !string.IsNullOrWhiteSpace(c.Party?.TaxNumber) && c.Scenario != InvoiceScenario.Export)
            .WithMessage("Vergi numarası 10 ya da 11 haneli olmalı.");
        // A buyer abroad has their own country's number.
        RuleFor(c => c.Party!.TaxNumber).MaximumLength(20)
            .When(c => c.Party is not null && c.Scenario == InvoiceScenario.Export);

        RuleFor(c => c.Party!).ChildRules(party =>
        {
            party.RuleFor(p => p.Name).MaximumLength(250);
            party.RuleFor(p => p.TaxOffice).MaximumLength(100);
            party.RuleFor(p => p.Country).MaximumLength(100);
            party.RuleFor(p => p.City).MaximumLength(100);
            party.RuleFor(p => p.District).MaximumLength(100);
            party.RuleFor(p => p.AddressLine).MaximumLength(500);
            party.RuleFor(p => p.Email).MaximumLength(150).EmailAddress().When(p => !string.IsNullOrWhiteSpace(p.Email));
            party.RuleFor(p => p.Phone).MaximumLength(50);
            party.RuleFor(p => p.PkAlias).MaximumLength(150);
        }).When(c => c.Party != null);

        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Description).NotEmpty().MaximumLength(500);
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.VatRate).InclusiveBetween(0, 100);
            line.RuleFor(l => l.DiscountRate).InclusiveBetween(0, 100);
            line.RuleFor(l => l.ProductCode).MaximumLength(100);
            line.RuleFor(l => l.UnitCode).MaximumLength(10);
            line.RuleFor(l => l.VatExemptionCode).MaximumLength(10);
            line.RuleFor(l => l.VatExemptionReason).MaximumLength(250);
            line.RuleFor(l => l.WithholdingCode).MaximumLength(10);
            line.RuleFor(l => l.WithholdingRate).InclusiveBetween(0, 100);
            line.RuleFor(l => l.Note).MaximumLength(500);
            line.RuleFor(l => l.CustomsCode).MaximumLength(20);
            line.RuleFor(l => l.Barcode).MaximumLength(100);
            line.RuleForEach(l => l.Discounts).ChildRules(discount =>
            {
                discount.RuleFor(d => d.Type).IsInEnum();
                discount.RuleFor(d => d.Value).GreaterThanOrEqualTo(0);
                discount.RuleFor(d => d.Value)
                    .LessThanOrEqualTo(100)
                    .When(d => d.Type == DiscountType.Percentage);
            });
        });
    }
}
