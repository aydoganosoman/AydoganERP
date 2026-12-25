using BuildingBlocks.Domain.Common;
using FluentValidation;

namespace TenantManagement.Application.Features.TenantBilling.Commands.UpsertTenantBillingProfile;

public class UpsertTenantBillingProfileCommandValidator : AbstractValidator<UpsertTenantBillingProfileCommand>
{
    public UpsertTenantBillingProfileCommandValidator()
    {
        RuleFor(c => c.CustomerType).IsInEnum();
        RuleFor(c => c.LegalTitle).NotEmpty().MaximumLength(250).WithMessage("Resmi fatura ünvanı zorunludur.");
        RuleFor(c => c.TaxNumber)
            .Matches("^[0-9]{10,11}$")
            .When(c => !string.IsNullOrWhiteSpace(c.TaxNumber))
            .WithMessage("Vergi numarası 10 haneli VKN veya 11 haneli TCKN olmalıdır.");
        RuleFor(c => c.TaxOffice).MaximumLength(100);
        RuleFor(c => c.MersisNo).MaximumLength(50);
        RuleFor(c => c.TradeRegisterNo).MaximumLength(50);
        RuleFor(c => c.EInvoiceAlias).MaximumLength(200);
        RuleFor(c => c.Country).MaximumLength(100);
        RuleFor(c => c.PostalCode).MaximumLength(20);
        RuleFor(c => c.AddressLine).MaximumLength(500);
        RuleFor(c => c.ContactName).MaximumLength(150);
        RuleFor(c => c.BillingEmail)
            .EmailAddress().MaximumLength(150)
            .When(c => !string.IsNullOrWhiteSpace(c.BillingEmail));
        RuleFor(c => c.Phone).MaximumLength(30);
        RuleFor(c => c.BillingCurrency).Must(CurrencyCodes.IsValid).WithMessage("Para birimi 3 harfli ISO 4217 kodu olmalı.");
        RuleFor(c => c.BillingCycle).IsInEnum();
        RuleFor(c => c.ContractNo).MaximumLength(100);
        RuleFor(c => c.AdminNotes).MaximumLength(1000);
    }
}
