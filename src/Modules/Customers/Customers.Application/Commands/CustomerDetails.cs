using BuildingBlocks.Application.Common.Validation;
using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using FluentValidation;

namespace Customers.Application.Commands;

// Items with an Id update that record; items without one are new.
public record BankAccountItem(Guid? Id, string Iban, string BankName, int CurrencyType = 0, int SortOrder = 0);
public record BranchItem(Guid? Id, string Name, string? Email, string? Phone, Guid? CityId, Guid? DistrictId, string? AddressLine);
public record ContactItem(Guid? Id, string Name, string Surname, string? Title, string? Gsm, string? Email);
public record NumberItem(Guid? Id, CustomerNumberType NumberType, string Description);
public record NoteItem(Guid? Id, DateTime Date, string Note);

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
    string? Email { get; }
    string? Phone { get; }
    string? Fax { get; }
    string? Website { get; }
    Guid? CityId { get; }
    Guid? DistrictId { get; }
    string? AddressLine { get; }
    IReadOnlyList<BankAccountItem>? BankAccounts { get; }
    IReadOnlyList<BranchItem>? Branches { get; }
    IReadOnlyList<ContactItem>? Contacts { get; }
    IReadOnlyList<NumberItem>? Numbers { get; }
    IReadOnlyList<NoteItem>? Notes { get; }
}

public static class CustomerDetailsExtensions
{
    public static TaxInfo ToTaxInfo(this ICustomerDetails d) => new(d.TaxNumber, d.TaxOffice);
    public static ContactInfo ToContact(this ICustomerDetails d) => new(d.Email, d.Phone, d.Fax, d.Website);
    public static Address ToAddress(this ICustomerDetails d) => new(d.CityId, d.DistrictId, d.AddressLine);

    /// <summary>Makes the customer's child records match the request.</summary>
    public static void SyncChildren(this Customer customer, ICustomerDetails details)
    {
        Sync(customer.BankAccounts, details.BankAccounts, b => b.Id, i => i.Id,
            (b, i) => b.Update(i.Iban, i.BankName, i.CurrencyType, i.SortOrder),
            i => new CustomerBankAccount(Guid.NewGuid(), customer.Id, i.Iban, i.BankName, i.CurrencyType, i.SortOrder));

        Sync(customer.Branches, details.Branches, b => b.Id, i => i.Id,
            (b, i) => b.Update(i.Name, new ContactInfo(i.Email, i.Phone), new Address(i.CityId, i.DistrictId, i.AddressLine)),
            i => new CustomerBranch(Guid.NewGuid(), customer.Id, i.Name, new ContactInfo(i.Email, i.Phone), new Address(i.CityId, i.DistrictId, i.AddressLine)));

        Sync(customer.Contacts, details.Contacts, c => c.Id, i => i.Id,
            (c, i) => c.Update(i.Name, i.Surname, i.Title, i.Gsm, i.Email),
            i => new CustomerContact(Guid.NewGuid(), customer.Id, i.Name, i.Surname, i.Title, i.Gsm, i.Email));

        Sync(customer.Numbers, details.Numbers, n => n.Id, i => i.Id,
            (n, i) => n.Update(i.NumberType, i.Description),
            i => new CustomerNumber(Guid.NewGuid(), customer.Id, i.NumberType, i.Description));

        Sync(customer.Notes, details.Notes, n => n.Id, i => i.Id,
            (n, i) => n.Update(i.Date, i.Note),
            i => new CustomerNote(Guid.NewGuid(), customer.Id, i.Date, i.Note));
    }

    private static void Sync<TEntity, TItem>(List<TEntity> existing, IReadOnlyList<TItem>? items,
        Func<TEntity, Guid> entityId, Func<TItem, Guid?> itemId, Action<TEntity, TItem> update, Func<TItem, TEntity> create)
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
        RuleFor(c => c.TaxNumber).MaximumLength(20);
        RuleFor(c => c.TaxOffice).MaximumLength(100);
        RuleFor(c => c.Email).EmailAddress().MaximumLength(150).When(c => !string.IsNullOrEmpty(c.Email));
        RuleFor(c => c.Phone).MaximumLength(30);
        RuleFor(c => c.Fax).MaximumLength(30);
        RuleFor(c => c.Website).MaximumLength(250);
        RuleFor(c => c.AddressLine).MaximumLength(500);

        RuleForEach(c => c.BankAccounts).ChildRules(item =>
        {
            item.RuleFor(i => i.Iban).Must(Iban.IsValid).WithMessage("IBAN geçerli değil.");
            item.RuleFor(i => i.BankName).NotEmpty().MaximumLength(150);
        });
        RuleForEach(c => c.Branches).ChildRules(item =>
        {
            item.RuleFor(i => i.Name).NotEmpty().MaximumLength(150);
            item.RuleFor(i => i.Email).EmailAddress().MaximumLength(150).When(i => !string.IsNullOrEmpty(i.Email));
            item.RuleFor(i => i.Phone).MaximumLength(30);
            item.RuleFor(i => i.AddressLine).MaximumLength(500);
        });
        RuleForEach(c => c.Contacts).ChildRules(item =>
        {
            item.RuleFor(i => i.Name).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.Surname).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.Title).MaximumLength(100);
            item.RuleFor(i => i.Gsm).MaximumLength(30);
            item.RuleFor(i => i.Email).EmailAddress().MaximumLength(150).When(i => !string.IsNullOrEmpty(i.Email));
        });
        RuleForEach(c => c.Numbers).ChildRules(item =>
        {
            item.RuleFor(i => i.NumberType).IsInEnum();
            item.RuleFor(i => i.Description).NotEmpty().MaximumLength(100);
        });
        RuleForEach(c => c.Notes).ChildRules(item => item.RuleFor(i => i.Note).NotEmpty().MaximumLength(2000));
    }
}
