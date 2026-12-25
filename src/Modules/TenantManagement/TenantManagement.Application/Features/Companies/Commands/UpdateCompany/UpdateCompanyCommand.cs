using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Companies.Commands.UpdateCompany;

public record UpdateCompanyCommand(
    Guid Id,
    string Name,
    CompanyType CompanyType = CompanyType.Corporate,
    string? ShortName = null,
    string? TradeRegisterNo = null,
    string? TradeRegisterTitle = null,
    string? MersisNo = null,
    string? TapdkNo = null,
    string? HeadquartersAddress = null,
    string Currency = CurrencyCodes.Default,
    decimal Capital = 0,
    DateTime? EstablishmentDate = null,
    string? TaxNumber = null,
    string? TaxOffice = null,
    string? Email = null,
    string? Phone = null,
    string? Fax = null,
    string? Website = null,
    Guid? CityId = null,
    Guid? DistrictId = null,
    string? AddressLine = null)
    : ICommand<CompanyDto>, ICompanyDetails;
