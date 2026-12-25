using System;
using BuildingBlocks.Domain.Common;

namespace TenantManagement.Domain.Entities;

public enum BillingCycle
{
    Monthly = 0,
    Yearly = 1,
    Custom = 2
}

/// <summary>
/// Customer & invoicing profile of a tenant (1:1 with Tenant). Every tenant is a customer of the platform,
/// so subscription invoices are issued against this profile rather than any of the tenant's internal ERP companies.
/// </summary>
public class TenantBillingProfile
{
    public Guid TenantId { get; private set; }
    public CompanyType CustomerType { get; private set; } = CompanyType.Corporate;
    public string LegalTitle { get; private set; } = string.Empty;
    public string? TaxNumber { get; private set; }
    public string? TaxOffice { get; private set; }
    public string? MersisNo { get; private set; }
    public string? TradeRegisterNo { get; private set; }
    public bool IsEInvoiceTaxpayer { get; private set; }
    public string? EInvoiceAlias { get; private set; }
    public string Country { get; private set; } = "Türkiye";
    public Guid? CityId { get; private set; }
    public Guid? DistrictId { get; private set; }
    public string? PostalCode { get; private set; }
    public string? AddressLine { get; private set; }
    public string? ContactName { get; private set; }
    public string? BillingEmail { get; private set; }
    public string? Phone { get; private set; }
    public string BillingCurrency { get; private set; } = CurrencyCodes.Default;
    public BillingCycle BillingCycle { get; private set; } = BillingCycle.Monthly;
    public string? ContractNo { get; private set; }
    public string? AdminNotes { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    /// <summary>True when the minimum fields required to issue a Turkish e-Fatura/e-Arşiv invoice are populated.</summary>
    public bool IsComplete =>
        !string.IsNullOrWhiteSpace(LegalTitle)
        && !string.IsNullOrWhiteSpace(TaxNumber)
        && !string.IsNullOrWhiteSpace(AddressLine)
        && !string.IsNullOrWhiteSpace(BillingEmail)
        && (CustomerType == CompanyType.Individual || !string.IsNullOrWhiteSpace(TaxOffice));

    private TenantBillingProfile() { }

    public TenantBillingProfile(Guid tenantId)
    {
        TenantId = tenantId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Update(
        CompanyType customerType,
        string legalTitle,
        string? taxNumber,
        string? taxOffice,
        string? mersisNo,
        string? tradeRegisterNo,
        bool isEInvoiceTaxpayer,
        string? eInvoiceAlias,
        string? country,
        Guid? cityId,
        Guid? districtId,
        string? postalCode,
        string? addressLine,
        string? contactName,
        string? billingEmail,
        string? phone,
        string billingCurrency,
        BillingCycle billingCycle,
        string? contractNo,
        string? adminNotes)
    {
        CustomerType = customerType;
        LegalTitle = legalTitle?.Trim() ?? string.Empty;
        TaxNumber = TrimOrNull(taxNumber);
        TaxOffice = TrimOrNull(taxOffice);
        MersisNo = TrimOrNull(mersisNo);
        TradeRegisterNo = TrimOrNull(tradeRegisterNo);
        IsEInvoiceTaxpayer = isEInvoiceTaxpayer;
        EInvoiceAlias = isEInvoiceTaxpayer ? TrimOrNull(eInvoiceAlias) : null;
        Country = string.IsNullOrWhiteSpace(country) ? "Türkiye" : country.Trim();
        CityId = cityId;
        DistrictId = districtId;
        PostalCode = TrimOrNull(postalCode);
        AddressLine = TrimOrNull(addressLine);
        ContactName = TrimOrNull(contactName);
        BillingEmail = TrimOrNull(billingEmail);
        Phone = TrimOrNull(phone);
        BillingCurrency = CurrencyCodes.Normalize(billingCurrency);
        BillingCycle = billingCycle;
        ContractNo = TrimOrNull(contractNo);
        AdminNotes = TrimOrNull(adminNotes);
        UpdatedAt = DateTime.UtcNow;
    }

    public void CopyFromCompany(Company company)
    {
        CustomerType = company.CompanyType;
        LegalTitle = company.Name;
        TaxNumber = TrimOrNull(company.TaxNumber);
        TaxOffice = TrimOrNull(company.TaxOffice);
        MersisNo = TrimOrNull(company.MersisNo);
        TradeRegisterNo = TrimOrNull(company.TradeRegisterNo);
        CityId = company.CityId;
        DistrictId = company.DistrictId;
        AddressLine = TrimOrNull(company.AddressLine ?? company.HeadquartersAddress);
        BillingEmail = TrimOrNull(company.Email) ?? BillingEmail;
        Phone = TrimOrNull(company.Phone) ?? Phone;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
