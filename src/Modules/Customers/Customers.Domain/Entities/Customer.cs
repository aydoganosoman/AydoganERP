using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Customers.Domain.ValueObjects;
using Customers.Domain.Enums;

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

    /// <summary>Payment terms in days, offered as the due date on sales and purchase documents.</summary>
    public int? SalesDueDays { get; private set; }
    public int? PurchaseDueDays { get; private set; }

    /// <summary>Category groups. Ids of Shared module categories; no foreign key across modules.</summary>
    public Guid? CategoryId1 { get; private set; }
    public Guid? CategoryId2 { get; private set; }
    public Guid? CategoryId3 { get; private set; }

    /// <summary>Optional default price list id owned by Inventory; no foreign key across modules.</summary>
    public Guid? PriceListId { get; private set; }

    public const int MaxDueDays = 365;

    public List<CustomerBankAccount> BankAccounts { get; private set; } = new();
    public List<CustomerBranch> Branches { get; private set; } = new();
    public List<CustomerContact> Contacts { get; private set; } = new();
    public List<CustomerNumber> Numbers { get; private set; } = new();
    public List<CustomerNote> Notes { get; private set; } = new();
    public List<CustomerEInvoiceAlias> EInvoiceAliases { get; private set; } = new();

    // EF Core constructor
    private Customer() { }

    public Customer(
        Guid id,
        string code,
        string customerName,
        string? name,
        string? surName,
        CustomerType type,
        PartyType partyType,
        TaxInfo taxInfo,
        ContactInfo contact,
        Address address
    )
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code is required.", nameof(code));

        Id = id;
        Code = NormalizeCode(code);
        Status = CustomerStatus.Active;
        UpdateDetails(customerName, name, surName, type, partyType, taxInfo, contact, address);
    }

    /// <summary>Codes are stored uppercase so the unique index is case-insensitive.</summary>
    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    public void UpdateDetails(
        string customerName,
        string? name,
        string? surName,
        CustomerType type,
        PartyType partyType,
        TaxInfo taxInfo,
        ContactInfo contact,
        Address address
    )
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("CustomerName is required.", nameof(customerName));
        if (!Enum.IsDefined(type))
            throw new ArgumentException("Customer type is not valid.", nameof(type));
        if (!Enum.IsDefined(partyType))
            throw new ArgumentException("Party type is not valid.", nameof(partyType));

        CustomerName = customerName.Trim();
        Name = TrimToNull(name);
        SurName = TrimToNull(surName);
        Type = type;
        PartyType = partyType;
        TaxInfo = taxInfo;
        Contact = contact;
        Address = address.Normalized();
    }

    public void SetDueDays(int? salesDueDays, int? purchaseDueDays)
    {
        Guard.Against(salesDueDays is < 0 or > MaxDueDays, $"Satış vade günü 0 ile {MaxDueDays} arasında olmalı.");
        Guard.Against(purchaseDueDays is < 0 or > MaxDueDays, $"Alış vade günü 0 ile {MaxDueDays} arasında olmalı.");

        SalesDueDays = salesDueDays;
        PurchaseDueDays = purchaseDueDays;
    }

    public void SetCategories(Guid? categoryId1, Guid? categoryId2, Guid? categoryId3)
    {
        CategoryId1 = categoryId1 == Guid.Empty ? null : categoryId1;
        CategoryId2 = categoryId2 == Guid.Empty ? null : categoryId2;
        CategoryId3 = categoryId3 == Guid.Empty ? null : categoryId3;
    }

    public void SetPriceList(Guid? priceListId) => PriceListId = priceListId == Guid.Empty ? null : priceListId;

    /// <summary>
    /// Makes the mailbox aliases match the given list. An alias may appear once per document kind,
    /// and each kind has at most one default. Existing rows are kept when their alias and kind are still listed.
    /// </summary>
    public void SetEInvoiceAliases(IReadOnlyList<EInvoiceAliasData> aliases)
    {
        var items = aliases.Select(a => a with { Alias = a.Alias?.Trim() ?? string.Empty }).ToList();

        foreach (var item in items)
        {
            Guard.Against(item.Alias.Length == 0, "Posta kutusu etiketi boş olamaz.");
            Guard.Against(item.Alias.Length > CustomerEInvoiceAlias.MaxAliasLength, "Posta kutusu etiketi çok uzun.");
            Guard.Against(!Enum.IsDefined(item.DocumentKind), "Posta kutusu belge türü geçerli değil.");
        }

        var duplicate = items
            .GroupBy(a => (Alias: a.Alias.ToLowerInvariant(), a.DocumentKind))
            .FirstOrDefault(g => g.Count() > 1);
        Guard.Against(
            duplicate != null,
            $"\"{duplicate?.First().Alias}\" etiketi aynı belge türü için birden fazla kez girilmiş."
        );

        Guard.Against(
            items.Where(a => a.IsDefault).GroupBy(a => a.DocumentKind).Any(g => g.Count() > 1),
            "Her belge türü için yalnızca bir varsayılan posta kutusu olabilir."
        );

        EInvoiceAliases.RemoveAll(existing => !items.Any(i => existing.Matches(i.Alias, i.DocumentKind)));
        foreach (var item in items)
        {
            var existing = EInvoiceAliases.FirstOrDefault(e => e.Matches(item.Alias, item.DocumentKind));
            if (existing != null)
            {
                existing.Update(item.Alias, item.IsDefault);
            }
            else
            {
                EInvoiceAliases.Add(new CustomerEInvoiceAlias(Guid.NewGuid(), Id, item.Alias, item.DocumentKind, item.IsDefault));
            }
        }
    }

    public void ChangeStatus(CustomerStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Customer status is not valid.", nameof(status));
        Status = status;
    }

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
