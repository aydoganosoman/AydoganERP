using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;

namespace Customers.Application.Features.Customers.Common;

public static class CustomerDetailsExtensions
{
    public static TaxInfo ToTaxInfo(this ICustomerDetails d) =>
        new(d.TaxNumber, d.TaxOffice, string.IsNullOrWhiteSpace(d.TaxOfficeCode) ? null : d.TaxOfficeCode.Trim());

    public static ContactInfo ToContact(this ICustomerDetails d) => new(d.Email, d.Phone, d.Fax, d.Website);

    public static Address ToAddress(this ICustomerDetails d) =>
        new(d.CityId, d.DistrictId, d.AddressLine, d.Neighborhood, d.Street, d.BuildingNumber, d.DoorNumber, d.PostalCode);

    public static void ApplyTerms(this Customer customer, ICustomerDetails details)
    {
        customer.SetDueDays(details.SalesDueDays, details.PurchaseDueDays);
        customer.SetCategories(details.CategoryId1, details.CategoryId2, details.CategoryId3);
        customer.SetPriceList(details.PriceListId);
    }

    public static void SyncChildren(this Customer customer, ICustomerDetails details, NoteAuthor author)
    {
        if (details.EInvoiceAliases != null)
        {
            customer.SetEInvoiceAliases(
                details.EInvoiceAliases.Select(a => new EInvoiceAliasData(a.Alias, a.DocumentKind, a.IsDefault)).ToList());
        }

        Sync(
            customer.BankAccounts,
            details.BankAccounts,
            b => b.Id,
            i => i.Id,
            (b, i) => b.Update(i.Iban, i.BankName, i.CurrencyType, i.SortOrder),
            i => new CustomerBankAccount(Guid.NewGuid(), customer.Id, i.Iban, i.BankName, i.CurrencyType, i.SortOrder));

        Sync(
            customer.Branches,
            details.Branches,
            b => b.Id,
            i => i.Id,
            (b, i) => b.Update(i.Name, new ContactInfo(i.Email, i.Phone), i.ToAddress()),
            i => new CustomerBranch(Guid.NewGuid(), customer.Id, i.Name, new ContactInfo(i.Email, i.Phone), i.ToAddress()));

        Sync(
            customer.Contacts,
            details.Contacts,
            c => c.Id,
            i => i.Id,
            (c, i) => c.Update(i.Name, i.Surname, i.Title, i.Gsm, i.Email),
            i => new CustomerContact(Guid.NewGuid(), customer.Id, i.Name, i.Surname, i.Title, i.Gsm, i.Email));

        Sync(
            customer.Numbers,
            details.Numbers,
            n => n.Id,
            i => i.Id,
            (n, i) => n.Update(i.NumberType, i.Description),
            i => new CustomerNumber(Guid.NewGuid(), customer.Id, i.NumberType, i.Description));

        Sync(
            customer.Notes,
            details.Notes,
            n => n.Id,
            i => i.Id,
            (n, i) => n.Update(i.Date, i.Note),
            i => new CustomerNote(Guid.NewGuid(), customer.Id, i.Date, i.Note, author.UserEmail, author.Now));
    }

    private static void Sync<TEntity, TItem>(
        List<TEntity> existing,
        IReadOnlyList<TItem>? items,
        Func<TEntity, Guid> entityId,
        Func<TItem, Guid?> itemId,
        Action<TEntity, TItem> update,
        Func<TItem, TEntity> create)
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
