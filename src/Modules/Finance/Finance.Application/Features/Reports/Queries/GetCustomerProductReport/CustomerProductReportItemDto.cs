using BuildingBlocks.Application.OpenApi;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProductReport;

public sealed record CustomerProductReportItemDto(
    Guid? ProductId,
    string? Sku,
    [property: ApiField(Sortable = true)] string ProductName,
    string UnitCode,
    [property: ApiField(Sortable = true)] decimal TotalQuantity,
    decimal AverageUnitPrice,
    decimal NetTotal,
    decimal VatTotal,
    [property: ApiField(Sortable = true)] decimal GrandTotal,
    [property: ApiField(Filterable = true)] string Currency,
    int DocumentCount);
