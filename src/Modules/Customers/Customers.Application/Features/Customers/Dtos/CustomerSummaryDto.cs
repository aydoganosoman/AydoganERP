using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Dtos;

public record CustomerSummaryDto(
    Guid Id,
    string Code,
    string CustomerName,
    CustomerType Type,
    PartyType PartyType,
    CustomerStatus Status,
    TaxInfo TaxInfo,
    ContactInfo Contact,
    Guid? CityId,
    string? CityName = null);
