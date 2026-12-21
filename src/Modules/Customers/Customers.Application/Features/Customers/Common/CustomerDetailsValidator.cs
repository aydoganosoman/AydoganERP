using BuildingBlocks.Application.Common.Validation;
using Customers.Domain.Entities;
using FluentValidation;

namespace Customers.Application.Features.Customers.Common;

public abstract class CustomerDetailsValidator<T> : AbstractValidator<T>
    where T : ICustomerDetails
{
    protected CustomerDetailsValidator()
    {
        RuleFor(c => c.CustomerName).NotEmpty().MaximumLength(250);
        RuleFor(c => c.Name).MaximumLength(100);
        RuleFor(c => c.SurName).MaximumLength(100);
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.PartyType).IsInEnum();
        RuleFor(c => c.TaxNumber)
            .Must(n => n!.Trim().Length is 10 or 11 && n.Trim().All(char.IsAsciiDigit))
            .WithMessage("VKN 10, TCKN 11 haneli bir sayı olmalı.")
            .When(c => !string.IsNullOrWhiteSpace(c.TaxNumber));
        RuleFor(c => c.TaxOffice).MaximumLength(100);
        RuleFor(c => c.TaxOfficeCode).MaximumLength(10);
        RuleFor(c => c.Email).EmailAddress().MaximumLength(150).When(c => !string.IsNullOrEmpty(c.Email));
        RuleFor(c => c.Phone).MaximumLength(30);
        RuleFor(c => c.Fax).MaximumLength(30);
        RuleFor(c => c.Website).MaximumLength(250);
        RuleFor(c => c.AddressLine).MaximumLength(500);
        RuleFor(c => c.Neighborhood).MaximumLength(150);
        RuleFor(c => c.Street).MaximumLength(150);
        RuleFor(c => c.BuildingNumber).MaximumLength(20);
        RuleFor(c => c.DoorNumber).MaximumLength(20);
        RuleFor(c => c.PostalCode)
            .Matches("^[0-9]{5}$")
            .WithMessage("Posta kodu 5 haneli olmalı.")
            .When(c => !string.IsNullOrWhiteSpace(c.PostalCode));
        RuleFor(c => c.SalesDueDays).InclusiveBetween(0, Customer.MaxDueDays);
        RuleFor(c => c.PurchaseDueDays).InclusiveBetween(0, Customer.MaxDueDays);

        RuleForEach(c => c.EInvoiceAliases)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Alias).NotEmpty().MaximumLength(CustomerEInvoiceAlias.MaxAliasLength);
                item.RuleFor(i => i.Alias)
                    .Must(a => a.Trim().StartsWith("urn:mail:", StringComparison.OrdinalIgnoreCase))
                    .WithMessage("Posta kutusu etiketi \"urn:mail:\" ile başlamalı.")
                    .When(i => !string.IsNullOrWhiteSpace(i.Alias));
                item.RuleFor(i => i.DocumentKind).IsInEnum();
            });

        RuleForEach(c => c.BankAccounts)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Iban).Must(Iban.IsValid).WithMessage("IBAN geçerli değil.");
                item.RuleFor(i => i.BankName).NotEmpty().MaximumLength(150);
            });
        RuleForEach(c => c.Branches)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Name).NotEmpty().MaximumLength(150);
                item.RuleFor(i => i.Email).EmailAddress().MaximumLength(150).When(i => !string.IsNullOrEmpty(i.Email));
                item.RuleFor(i => i.Phone).MaximumLength(30);
                item.RuleFor(i => i.AddressLine).MaximumLength(500);
                item.RuleFor(i => i.Neighborhood).MaximumLength(150);
                item.RuleFor(i => i.Street).MaximumLength(150);
                item.RuleFor(i => i.BuildingNumber).MaximumLength(20);
                item.RuleFor(i => i.DoorNumber).MaximumLength(20);
                item.RuleFor(i => i.PostalCode)
                    .Matches("^[0-9]{5}$")
                    .WithMessage("Posta kodu 5 haneli olmalı.")
                    .When(i => !string.IsNullOrWhiteSpace(i.PostalCode));
            });
        RuleForEach(c => c.Contacts)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.Name).NotEmpty().MaximumLength(100);
                item.RuleFor(i => i.Surname).NotEmpty().MaximumLength(100);
                item.RuleFor(i => i.Title).MaximumLength(100);
                item.RuleFor(i => i.Gsm).MaximumLength(30);
                item.RuleFor(i => i.Email).EmailAddress().MaximumLength(150).When(i => !string.IsNullOrEmpty(i.Email));
            });
        RuleForEach(c => c.Numbers)
            .ChildRules(item =>
            {
                item.RuleFor(i => i.NumberType).IsInEnum();
                item.RuleFor(i => i.Description).NotEmpty().MaximumLength(100);
            });
        RuleForEach(c => c.Notes).ChildRules(item => item.RuleFor(i => i.Note).NotEmpty().MaximumLength(2000));
    }
}
