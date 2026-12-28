using BuildingBlocks.Application.OpenApi;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProfitabilityReport;

public sealed record CustomerProfitabilityItemDto(
    Guid? ProductId,
    string? Sku,
    string? ProductName,
    decimal GrossSales,
    decimal SalesReturns,
    [property: ApiField(Sortable = true)] decimal NetSales,
    decimal CostOfGoodsSold,
    [property: ApiField(Sortable = true)] decimal GrossProfit,
    [property: ApiField(Sortable = true)] decimal GrossMarginPercent,
    [property: ApiField(Filterable = true)] string Currency);
