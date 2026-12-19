using BuildingBlocks.Application.Common.Validation;
using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using FluentValidation;

namespace Customers.Application.Commands;

// Items with an Id update that record; items without one are new.
public record BankAccountItem(Guid? Id, string Iban, string BankName, int CurrencyType = 0, int SortOrder = 0);

public record BranchItem(
    Guid? Id,
    string Name,
    string? Email,
    string? Phone,
    Guid? CityId,
    Guid? DistrictId,
    string? AddressLine,
    string? Neighborhood = null,
    string? Street = null,
    string? BuildingNumber = null,
    string? DoorNumber = null,
    string? PostalCode = null
)
{
    public Address ToAddress() =>
        new(CityId, DistrictId, AddressLine, Neighborhood, Street, BuildingNumber, DoorNumber, PostalCode);
}

public record ContactItem(Guid? Id, string Name, string Surname, string? Title, string? Gsm, string? Email);

public record NumberItem(Guid? Id, CustomerNumberType NumberType, string Description);

public record NoteItem(Guid? Id, DateTime Date, string Note);

// Aliases are matched by alias text and document kind, so they carry no id.
public record EInvoiceAliasItem(string Alias, EInvoiceDocumentKind DocumentKind, bool IsDefault = false);

/// <summary>Who is saving, stamped on notes written in this save.</summary>
public record NoteAuthor(string? UserEmail, DateTime Now);

/// <summary>Fields shared by create and update. A null list means "leave as is".</summary>
public interface ICustomerDetails
{
    string CustomerName { get; }
    string? Name { get; }
    string? SurName { get; }
    CustomerType Type { get; }
    PartyType PartyType { get; }
    string? TaxNumber { get; }
    string? TaxOffice { get; }
    string? TaxOfficeCode { get; }
    string? Email { get; }
    string? Phone { get; }
    string? Fax { get; }
    string? Website { get; }
    Guid? CityId { get; }
    Guid? DistrictId { get; }
    string? AddressLine { get; }
    string? Neighborhood { get; }
    string? Street { get; }
    string? BuildingNumber { get; }
    string? DoorNumber { get; }
    string? PostalCode { get; }
    int? SalesDueDays { get; }
    int? PurchaseDueDays { get; }
    Guid? CategoryId1 { get; }
    Guid? CategoryId2 { get; }
    Guid? CategoryId3 { get; }
    IReadOnlyList<EInvoiceAliasItem>? EInvoiceAliases { get; }
    IReadOnlyList<BankAccountItem>? BankAccounts { get; }
    IReadOnlyList<BranchItem>? Branches { get; }
    IReadOnlyList<ContactItem>? Contacts { get; }
    IReadOnlyList<NumberItem>? Numbers { get; }
    IReadOnlyList<NoteItem>? Notes { get; }
}

public static class CustomerDetailsExtensions
{
    public static TaxInfo ToTaxInfo(this ICustomerDetails d) =>
        new(d.TaxNumber, d.TaxOffice, string.IsNullOrWhiteSpace(d.TaxOfficeCode) ? null : d.TaxOfficeCode.Trim());

    public static ContactInfo ToContact(this ICustomerDetails d) => new(d.Email, d.Phone, d.Fax, d.Website);

    public static Address ToAddress(this ICustomerDetails d) =>
        new(d.CityId, d.DistrictId, d.AddressLine, d.Neighborhood, d.Street, d.BuildingNumber, d.DoorNumber, d.PostalCode);

    /// <summary>Sets the fields outside the customer's main details: due days and category groups.</summary>
    public static void ApplyTerms(this Customer customer, ICustomerDetails details)
    {
        customer.SetDueDays(details.SalesDueDays, details.PurchaseDueDays);
        customer.SetCategories(details.CategoryId1, details.CategoryId2, details.CategoryId3);
    }

    /// <summary>Makes the customer's child records match the request.</summary>
    public static void SyncChildren(this Customer customer, ICustomerDetails details, NoteAuthor author)
    {
        if (details.EInvoiceAliases != null)
        {
            customer.SetEInvoiceAliases(
                details.EInvoiceAliases.Select(a => new EInvoiceAliasData(a.Alias, a.DocumentKind, a.IsDefault)).ToList()
            );
        }

        Sync(
            customer.BankAccounts,
            details.BankAccounts,
            b => b.Id,
            i => i.Id,
            (b, i) => b.Update(i.Iban, i.BankName, i.CurrencyType, i.SortOrder),
            i => new CustomerBankAccount(Guid.NewGuid(), customer.Id, i.Iban, i.BankName, i.CurrencyType, i.SortOrder)
        );

        Sync(
            customer.Branches,
            details.Branches,
            b => b.Id,
            i => i.Id,
            (b, i) => b.Update(i.Name, new ContactInfo(i.Email, i.Phone), i.ToAddress()),
            i => new CustomerBranch(Guid.NewGuid(), customer.Id, i.Name, new ContactInfo(i.Email, i.Phone), i.ToAddress())
        );

        Sync(
            customer.Contacts,
            details.Contacts,
            c => c.Id,
            i => i.Id,
            (c, i) => c.Update(i.Name, i.Surname, i.Title, i.Gsm, i.Email),
            i => new CustomerContact(Guid.NewGuid(), customer.Id, i.Name, i.Surname, i.Title, i.Gsm, i.Email)
        );

        Sync(
            customer.Numbers,
            details.Numbers,
            n => n.Id,
            i => i.Id,
            (n, i) => n.Update(i.NumberType, i.Description),
            i => new CustomerNumber(Guid.NewGuid(), customer.Id, i.NumberType, i.Description)
        );

        Sync(
            customer.Notes,
            details.Notes,
            n => n.Id,
            i => i.Id,
            (n, i) => n.Update(i.Date, i.Note),
            i => new CustomerNote(Guid.NewGuid(), customer.Id, i.Date, i.Note, author.UserEmail, author.Now)
        );
    }

    private static void Sync<TEntity, TItem>(
        List<TEntity> existing,
        IReadOnlyList<TItem>? items,
        Func<TEntity, Guid> entityId,
        Func<TItem, Guid?> itemId,
        Action<TEntity, TItem> update,
        Func<TItem, TEntity> create
    )
    {
        if (items == null)
        {
            return;
        }

        var requestedIds = items.Select(itemId).Where(id => id.HasValue).Select(id => id!.Value).ToHashSet();
        var unknownId = requestedIds.Except(existing.Select(entityId)).Cast<Guid?>().FirstOrDefault();
        if (unknownId.HasValue)
        {
            throw new BuildingBlocks.Application.Common.Exceptions.NotFoundException(typeof(TEntity).Name, unknownId.Value);
        }

        existing.RemoveAll(entity => !requestedIds.Contains(entityId(entity)));

        foreach (var item in items)
        {
            if (itemId(item) is { } id)
            {
                update(existing.First(entity => entityId(entity) == id), item);
            }
            else
            {
                existing.Add(create(item));
            }
        }
    }
}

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
        // A VKN has 10 digits and a TCKN 11; empty is allowed. The check digit is not computed, so test numbers still pass.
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
