using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Dtos;

public record CustomerLookupAliasDto(string Alias, EInvoiceDocumentKind DocumentKind, bool IsDefault);

public record CustomerLookupBranchDto(
    Guid Id,
    string Name,
    string? AddressLine,
    string? Neighborhood,
    string? Street,
    string? BuildingNumber,
    string? DoorNumber,
    string? PostalCode,
    Guid? CityId,
    string? CityName,
    Guid? DistrictId,
    string? DistrictName,
    string? Email,
    string? Phone);

/// <summary>What invoice and despatch forms need to fill the buyer or seller from a customer card.</summary>
public record CustomerLookupDto(
    Guid Id,
    string Code,
    string Name,
    string? FirstName,
    string? FamilyName,
    CustomerType Type,
    PartyType PartyType,
    CustomerStatus Status,
    string? TaxNumber,
    string? TaxOffice,
    string? TaxOfficeCode,
    string? AddressLine,
    string? Neighborhood,
    string? Street,
    string? BuildingNumber,
    string? DoorNumber,
    string? PostalCode,
    Guid? CityId,
    string? CityName,
    Guid? DistrictId,
    string? DistrictName,
    string Country,
    string? Email,
    string? Phone,
    int? SalesDueDays,
    int? PurchaseDueDays,
    IReadOnlyList<CustomerLookupAliasDto> Aliases,
    IReadOnlyList<CustomerLookupBranchDto> Branches,
    Guid? PriceListId = null);
