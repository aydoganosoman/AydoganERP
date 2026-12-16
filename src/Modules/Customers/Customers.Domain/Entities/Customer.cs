using BuildingBlocks.Domain.Interfaces;
using Customers.Domain.ValueObjects;

namespace Customers.Domain.Entities;

public class Customer : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Code { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string? Name { get; private set; }
    public string? SurName { get; private set; }
    public CustomerType Type { get; private set; }
    public PartyType PartyType { get; private set; }
    public CustomerStatus Status { get; private set; }
    public TaxInfo TaxInfo { get; private set; } = TaxInfo.Empty;
    public ContactInfo Contact { get; private set; } = ContactInfo.Empty;
    public Address Address { get; private set; } = Address.Empty;

    public List<CustomerBankAccount> BankAccounts { get; private set; } = new();
    public List<CustomerBranch> Branches { get; private set; } = new();
    public List<CustomerContact> Contacts { get; private set; } = new();
    public List<CustomerNumber> Numbers { get; private set; } = new();
    public List<CustomerNote> Notes { get; private set; } = new();

    // EF Core constructor
    private Customer() { }

    public Customer(Guid id, string code, string customerName, string? name, string? surName,
        CustomerType type, PartyType partyType, TaxInfo taxInfo, ContactInfo contact, Address address)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Code is required.", nameof(code));

        Id = id;
        Code = NormalizeCode(code);
        Status = CustomerStatus.Active;
        UpdateDetails(customerName, name, surName, type, partyType, taxInfo, contact, address);
    }

    /// <summary>Codes are stored uppercase so the unique index is case-insensitive.</summary>
    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    public void UpdateDetails(string customerName, string? name, string? surName, CustomerType type,
        PartyType partyType, TaxInfo taxInfo, ContactInfo contact, Address address)
    {
        if (string.IsNullOrWhiteSpace(customerName)) throw new ArgumentException("CustomerName is required.", nameof(customerName));
        if (!Enum.IsDefined(type)) throw new ArgumentException("Customer type is not valid.", nameof(type));
        if (!Enum.IsDefined(partyType)) throw new ArgumentException("Party type is not valid.", nameof(partyType));

        CustomerName = customerName.Trim();
        Name = TrimToNull(name);
        SurName = TrimToNull(surName);
        Type = type;
        PartyType = partyType;
        TaxInfo = taxInfo;
        Contact = contact;
        Address = address;
    }

    public void ChangeStatus(CustomerStatus status)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentException("Customer status is not valid.", nameof(status));
        Status = status;
    }

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
