using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Customers.Domain.Entities;
using Customers.Domain.Enums;
using Customers.Domain.ValueObjects;

namespace Customers.Application.Features.Customers.Dtos;

public record CustomerSummaryDto(
    Guid Id,
    [property: ApiField(Sortable = true)] string Code,
    [property: ApiField(Sortable = true)] string CustomerName,
    [property: ApiField(Filterable = true)] CustomerType Type,
    [property: ApiField(Filterable = true)] PartyType PartyType,
    [property: ApiField(Sortable = true, Filterable = true)] CustomerStatus Status,
    TaxInfo TaxInfo,
    ContactInfo Contact,
    [property: ApiField(Filterable = true)] Guid? CityId,
    [property: ApiField(SourceModule = "SystemReference", Freshness = DataFreshness.Realtime, Sortable = true)] string? CityName = null,
    [property: ApiField(SourceModule = "Finance", Freshness = DataFreshness.Eventual, Sortable = true)] decimal DebitTotal = 0m,
    [property: ApiField(SourceModule = "Finance", Freshness = DataFreshness.Eventual, Sortable = true)] decimal CreditTotal = 0m,
    [property: ApiField(SourceModule = "Finance", Freshness = DataFreshness.Eventual, Sortable = true, Filterable = true)] decimal Balance = 0m,
    [property: ApiField(SourceModule = "Finance", Freshness = DataFreshness.Eventual)] IReadOnlyList<CustomerCurrencyBalanceDto>? CurrencyBalances = null,
    [property: ApiField(Filterable = true)] Guid? PriceListId = null);
