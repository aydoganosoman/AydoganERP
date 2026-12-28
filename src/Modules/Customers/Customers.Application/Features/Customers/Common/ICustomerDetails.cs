using BuildingBlocks.Domain.Common;
using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Common;

// Items with an Id update that record; items without one are new.
public record BankAccountItem(Guid? Id, string Iban, string BankName, string CurrencyType = CurrencyCodes.Default, int SortOrder = 0);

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
    string? PostalCode = null)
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
    Guid? PriceListId { get; }
    IReadOnlyList<EInvoiceAliasItem>? EInvoiceAliases { get; }
    IReadOnlyList<BankAccountItem>? BankAccounts { get; }
    IReadOnlyList<BranchItem>? Branches { get; }
    IReadOnlyList<ContactItem>? Contacts { get; }
    IReadOnlyList<NumberItem>? Numbers { get; }
    IReadOnlyList<NoteItem>? Notes { get; }
}
