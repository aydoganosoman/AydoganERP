using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Commands.UpsertTenantBillingProfile;

public record UpsertTenantBillingProfileCommand(
    Guid TenantId,
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? MersisNo,
    string? TradeRegisterNo,
    bool IsEInvoiceTaxpayer,
    string? EInvoiceAlias,
    string? Country,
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
    string? AdminNotes) : ICommand<TenantBillingProfileDto>;
