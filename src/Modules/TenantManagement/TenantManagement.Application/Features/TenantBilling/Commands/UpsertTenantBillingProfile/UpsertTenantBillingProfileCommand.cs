using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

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
    string BillingCurrency,
    BillingCycle BillingCycle,
    string? ContractNo,
    string? AdminNotes) : ICommand<TenantBillingProfileDto>;
