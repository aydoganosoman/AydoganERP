using BuildingBlocks.Domain.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Dtos;

public record TenantBillingProfileDto(
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? MersisNo,
    string? TradeRegisterNo,
    bool IsEInvoiceTaxpayer,
    string? EInvoiceAlias,
    string Country,
    Guid? CityId,
    Guid? DistrictId,
    string? PostalCode,
    string? AddressLine,
    string? ContactName,
    string? BillingEmail,
    string? Phone,
    CurrencyCode BillingCurrency,
    BillingCycle BillingCycle,
    string? ContractNo,
    string? AdminNotes,
    DateTime UpdatedAt,
    bool IsComplete)
{
    public static TenantBillingProfileDto From(TenantBillingProfile b) => new(
        b.CustomerType, b.LegalTitle, b.TaxNumber, b.TaxOffice, b.MersisNo, b.TradeRegisterNo,
        b.IsEInvoiceTaxpayer, b.EInvoiceAlias, b.Country, b.CityId, b.DistrictId, b.PostalCode, b.AddressLine,
        b.ContactName, b.BillingEmail, b.Phone, b.BillingCurrency, b.BillingCycle, b.ContractNo, b.AdminNotes,
        b.UpdatedAt, b.IsComplete);
}
