using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Dtos;

public record InitialBillingInput(
    CompanyType CustomerType,
    string LegalTitle,
    string? TaxNumber,
    string? TaxOffice,
    string? BillingEmail,
    string? Phone,
    string? AddressLine);
