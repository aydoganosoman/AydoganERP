using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Customers.Domain.ValueObjects;
using Customers.Domain.Enums;

namespace Customers.Domain.Entities;

public class CustomerBankAccount : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public string Iban { get; private set; } = null!;
    public string BankName { get; private set; } = null!;
    public string CurrencyType { get; private set; } = CurrencyCodes.Default;
    public int SortOrder { get; private set; }

    private CustomerBankAccount() { }

    public CustomerBankAccount(Guid id, Guid customerId, string iban, string bankName, string currencyType, int sortOrder)
    {
        Id = id;
        CustomerId = customerId;
        Update(iban, bankName, currencyType, sortOrder);
    }

    public void Update(string iban, string bankName, string currencyType, int sortOrder)
    {
        Iban = iban.Replace(" ", string.Empty).ToUpperInvariant();
        BankName = bankName.Trim();
        CurrencyType = CurrencyCodes.NormalizeOrDefault(currencyType);
        SortOrder = sortOrder;
    }
}

public class CustomerBranch : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    public ContactInfo Contact { get; private set; } = ContactInfo.Empty;
    public Address Address { get; private set; } = Address.Empty;

    private CustomerBranch() { }

    public CustomerBranch(Guid id, Guid customerId, string name, ContactInfo contact, Address address)
    {
        Id = id;
        CustomerId = customerId;
        Update(name, contact, address);
    }

    public void Update(string name, ContactInfo contact, Address address)
    {
        Name = name.Trim();
        Contact = contact;
        Address = address.Normalized();
    }
}

public class CustomerContact : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Surname { get; private set; } = null!;
    public string? Title { get; private set; }
    public string? Gsm { get; private set; }
    public string? Email { get; private set; }

    private CustomerContact() { }

    public CustomerContact(Guid id, Guid customerId, string name, string surname, string? title, string? gsm, string? email)
    {
        Id = id;
        CustomerId = customerId;
        Update(name, surname, title, gsm, email);
    }

    public void Update(string name, string surname, string? title, string? gsm, string? email)
    {
        Name = name.Trim();
        Surname = surname.Trim();
        Title = title;
        Gsm = gsm;
        Email = email;
    }
}

public class CustomerNumber : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public CustomerNumberType NumberType { get; private set; }
    public string Description { get; private set; } = null!;

    private CustomerNumber() { }

    public CustomerNumber(Guid id, Guid customerId, CustomerNumberType numberType, string description)
    {
        Id = id;
        CustomerId = customerId;
        Update(numberType, description);
    }

    public void Update(CustomerNumberType numberType, string description)
    {
        NumberType = numberType;
        Description = description.Trim();
    }
}

public class CustomerNote : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public DateTime Date { get; private set; }
    public string Note { get; private set; } = null!;

    /// <summary>Who wrote the note (user e-mail) and when; set once, editing the note keeps them. Null on older notes.</summary>
    public string? CreatedBy { get; private set; }
    public DateTime? CreatedAt { get; private set; }

    private CustomerNote() { }

    public CustomerNote(Guid id, Guid customerId, DateTime date, string note, string? createdBy, DateTime createdAt)
    {
        Id = id;
        CustomerId = customerId;
        CreatedBy = string.IsNullOrWhiteSpace(createdBy) ? null : createdBy.Trim();
        CreatedAt = DateTime.SpecifyKind(createdAt, DateTimeKind.Utc);
        Update(date, note);
    }

    public void Update(DateTime date, string note)
    {
        Date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
        Note = note;
    }
}

public record EInvoiceAliasData(string Alias, EInvoiceDocumentKind DocumentKind, bool IsDefault);

/// <summary>A GİB mailbox alias (posta kutusu etiketi, e.g. urn:mail:defaultpk@firma.com.tr) the customer receives e-documents on.</summary>
public class CustomerEInvoiceAlias : ICompanyEntity
{
    public const int MaxAliasLength = 250;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public string Alias { get; private set; } = null!;
    public EInvoiceDocumentKind DocumentKind { get; private set; }
    public bool IsDefault { get; private set; }

    private CustomerEInvoiceAlias() { }

    internal CustomerEInvoiceAlias(Guid id, Guid customerId, string alias, EInvoiceDocumentKind documentKind, bool isDefault)
    {
        Id = id;
        CustomerId = customerId;
        DocumentKind = documentKind;
        Update(alias, isDefault);
    }

    internal bool Matches(string alias, EInvoiceDocumentKind documentKind) =>
        DocumentKind == documentKind && string.Equals(Alias, alias, StringComparison.OrdinalIgnoreCase);

    internal void Update(string alias, bool isDefault)
    {
        Alias = alias;
        IsDefault = isDefault;
    }
}
