using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Invoices;

public record InvoicePartyInput(
    string? TaxNumber = null,
    string? Name = null,
    string? TaxOffice = null,
    string? Country = null,
    string? City = null,
    string? District = null,
    string? AddressLine = null,
    string? Email = null,
    string? Phone = null,
    string? PkAlias = null)
{
    public InvoiceParty ToDomain() =>
        new(TaxNumber, Name, TaxOffice, Country, City, District, AddressLine, Email, Phone, PkAlias);
}

public record InvoiceLineItem(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate,
    string? ProductCode = null,
    string? UnitCode = null,
    decimal DiscountRate = 0,
    string? VatExemptionCode = null,
    string? VatExemptionReason = null,
    string? WithholdingCode = null,
    decimal? WithholdingRate = null)
{
    public InvoiceLineData ToDomain() =>
        new(ProductId, Description, Quantity, UnitPrice, VatRate, ProductCode, UnitCode, DiscountRate,
            VatExemptionCode, VatExemptionReason, WithholdingCode, WithholdingRate);
}

/// <summary>The fields shared by create and update.</summary>
public interface IInvoiceInput
{
    DateTime InvoiceDate { get; }
    Guid? CustomerId { get; }
    InvoicePartyInput? Party { get; }
    EDocumentType DocumentType { get; }
    InvoiceScenario? Scenario { get; }
    InvoiceKind Kind { get; }
    CurrencyCode Currency { get; }
    decimal ExchangeRate { get; }
    DateTime? DueDate { get; }
    string? Notes { get; }
    string? ReturnInvoiceNumber { get; }
    DateTime? ReturnInvoiceDate { get; }
    string? PaymentIban { get; }
    IReadOnlyList<InvoiceLineItem>? Lines { get; }
}

internal static class InvoiceInputMapping
{
    public static InvoiceHeader ToHeader(this IInvoiceInput input) =>
        new(input.InvoiceDate, input.CustomerId, (input.Party ?? new InvoicePartyInput()).ToDomain(),
            input.DocumentType, input.Scenario, input.Kind, input.Currency, input.ExchangeRate,
            input.DueDate, input.Notes, input.ReturnInvoiceNumber, input.ReturnInvoiceDate,
            input.PaymentIban);

    public static IEnumerable<InvoiceLineData> ToLines(this IInvoiceInput input) =>
        (input.Lines ?? []).Select(l => l.ToDomain());
}

/// <summary>Checks shape and lengths; GİB rules are checked by the invoice when it is issued.</summary>
public abstract class InvoiceInputValidator<T> : AbstractValidator<T> where T : IInvoiceInput
{
    protected InvoiceInputValidator()
    {
        RuleFor(c => c.InvoiceDate).NotEmpty();
        RuleFor(c => c.DocumentType).IsInEnum();
        RuleFor(c => c.Scenario).IsInEnum();
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Currency).IsInEnum();
        RuleFor(c => c.ExchangeRate).GreaterThan(0);
        RuleFor(c => c.Notes).MaximumLength(2000);
        RuleFor(c => c.ReturnInvoiceNumber).MaximumLength(50);
        RuleFor(c => c.PaymentIban)
            .Must(iban => Iban.Normalize(iban) is not { } value || Iban.IsValid(value))
            .WithMessage("The payment IBAN is not valid.");

        RuleFor(c => c.Party!).ChildRules(party =>
        {
            party.RuleFor(p => p.TaxNumber).Matches("^[0-9]{10,11}$").When(p => !string.IsNullOrWhiteSpace(p.TaxNumber))
                .WithMessage("The tax number must have 10 or 11 digits.");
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
        });
    }
}
