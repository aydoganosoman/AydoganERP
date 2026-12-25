using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Companies.Common;

public interface ICompanyDetails
{
    string Name { get; }
    CompanyType CompanyType { get; }
    string? ShortName { get; }
    string? TradeRegisterNo { get; }
    string? TradeRegisterTitle { get; }
    string? MersisNo { get; }
    string? TapdkNo { get; }
    string? HeadquartersAddress { get; }
    string Currency { get; }
    decimal Capital { get; }
    DateTime? EstablishmentDate { get; }
    string? TaxNumber { get; }
    string? TaxOffice { get; }
    string? Email { get; }
    string? Phone { get; }
    string? Fax { get; }
    string? Website { get; }
    Guid? CityId { get; }
    Guid? DistrictId { get; }
    string? AddressLine { get; }
}
