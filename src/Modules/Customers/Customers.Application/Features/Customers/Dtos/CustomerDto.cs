using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Dtos;

public record CustomerBankAccountDto(Guid Id, string Iban, string BankName, string CurrencyType, int SortOrder);

public record CustomerBranchDto(Guid Id, string Name, ContactInfo Contact, Address Address);

public record CustomerContactDto(Guid Id, string Name, string Surname, string? Title, string? Gsm, string? Email);

public record CustomerNumberDto(Guid Id, CustomerNumberType NumberType, string Description);

public record CustomerNoteDto(Guid Id, DateTime Date, string Note, string? CreatedBy, DateTime? CreatedAt);

public record CustomerEInvoiceAliasDto(Guid Id, string Alias, EInvoiceDocumentKind DocumentKind, bool IsDefault);

public record CustomerDto(
    Guid Id,
    string Code,
    string CustomerName,
    string? Name,
    string? SurName,
    CustomerType Type,
    PartyType PartyType,
    CustomerStatus Status,
    TaxInfo TaxInfo,
    ContactInfo Contact,
    Address Address,
    int? SalesDueDays,
    int? PurchaseDueDays,
    Guid? CategoryId1,
    Guid? CategoryId2,
    Guid? CategoryId3,
    IReadOnlyList<CustomerEInvoiceAliasDto> EInvoiceAliases,
    IReadOnlyList<CustomerBankAccountDto> BankAccounts,
    IReadOnlyList<CustomerBranchDto> Branches,
    IReadOnlyList<CustomerContactDto> Contacts,
    IReadOnlyList<CustomerNumberDto> Numbers,
    IReadOnlyList<CustomerNoteDto> Notes,
    Guid? PriceListId = null)
{
    public static CustomerDto From(Customer c) =>
        new(
            c.Id,
            c.Code,
            c.CustomerName,
            c.Name,
            c.SurName,
            c.Type,
            c.PartyType,
            c.Status,
            c.TaxInfo,
            c.Contact,
            c.Address,
            c.SalesDueDays,
            c.PurchaseDueDays,
            c.CategoryId1,
            c.CategoryId2,
            c.CategoryId3,
            c.EInvoiceAliases.OrderBy(a => a.DocumentKind)
                .ThenByDescending(a => a.IsDefault)
                .ThenBy(a => a.Alias)
                .Select(a => new CustomerEInvoiceAliasDto(a.Id, a.Alias, a.DocumentKind, a.IsDefault))
                .ToList(),
            c.BankAccounts.OrderBy(b => b.SortOrder)
                .Select(b => new CustomerBankAccountDto(b.Id, b.Iban, b.BankName, b.CurrencyType, b.SortOrder))
                .ToList(),
            c.Branches.OrderBy(b => b.Name).Select(b => new CustomerBranchDto(b.Id, b.Name, b.Contact, b.Address)).ToList(),
            c.Contacts.OrderBy(p => p.Name)
                .Select(p => new CustomerContactDto(p.Id, p.Name, p.Surname, p.Title, p.Gsm, p.Email))
                .ToList(),
            c.Numbers.OrderBy(n => n.NumberType).Select(n => new CustomerNumberDto(n.Id, n.NumberType, n.Description)).ToList(),
            c.Notes.OrderByDescending(n => n.Date)
                .ThenByDescending(n => n.CreatedAt)
                .Select(n => new CustomerNoteDto(n.Id, n.Date, n.Note, n.CreatedBy, n.CreatedAt))
                .ToList(),
            c.PriceListId);
}
