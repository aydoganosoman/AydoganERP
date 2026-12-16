using BuildingBlocks.Domain.Interfaces;
using Customers.Domain.ValueObjects;

namespace Customers.Domain.Entities;

public class CustomerBankAccount : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public string Iban { get; private set; } = null!;
    public string BankName { get; private set; } = null!;
    public int CurrencyType { get; private set; }
    public int SortOrder { get; private set; }

    private CustomerBankAccount() { }

    public CustomerBankAccount(Guid id, Guid customerId, string iban, string bankName, int currencyType, int sortOrder)
    {
        Id = id;
        CustomerId = customerId;
        Update(iban, bankName, currencyType, sortOrder);
    }

    public void Update(string iban, string bankName, int currencyType, int sortOrder)
    {
        Iban = iban.Replace(" ", string.Empty).ToUpperInvariant();
        BankName = bankName.Trim();
        CurrencyType = currencyType;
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
        Address = address;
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

    private CustomerNote() { }

    public CustomerNote(Guid id, Guid customerId, DateTime date, string note)
    {
        Id = id;
        CustomerId = customerId;
        Update(date, note);
    }

    public void Update(DateTime date, string note)
    {
        Date = DateTime.SpecifyKind(date, DateTimeKind.Utc);
        Note = note;
    }
}
