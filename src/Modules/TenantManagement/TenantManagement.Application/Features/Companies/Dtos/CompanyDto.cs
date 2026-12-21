using BuildingBlocks.Domain.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Companies.Dtos;

public record CompanyDto(
    Guid Id,
    string Name,
    bool IsDefault,
    CompanyStatus Status,
    CompanyType CompanyType,
    string? ShortName,
    string? TradeRegisterNo,
    string? TradeRegisterTitle,
    string? MersisNo,
    string? TapdkNo,
    string? HeadquartersAddress,
    CurrencyCode Currency,
    decimal Capital,
    DateTime? EstablishmentDate,
    string? TaxNumber,
    string? TaxOffice,
    string? Email,
    string? Phone,
    string? Fax,
    string? Website,
    Guid? CityId,
    Guid? DistrictId,
    string? AddressLine)
{
    public static CompanyDto From(Company c) => new(
        c.Id, c.Name, c.IsDefault, c.Status, c.CompanyType, c.ShortName, c.TradeRegisterNo, c.TradeRegisterTitle,
        c.MersisNo, c.TapdkNo, c.HeadquartersAddress, c.Currency, c.Capital, c.EstablishmentDate, c.TaxNumber, c.TaxOffice,
        c.Email, c.Phone, c.Fax, c.Website, c.CityId, c.DistrictId, c.AddressLine);
}
