using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProfitabilityReport;

public sealed record GetCustomerProfitabilityReportQuery(
    Guid CustomerId,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Currency = null,
    Guid? WarehouseId = null,
    string? GroupBy = null,
    string? SortBy = null,
    bool SortDesc = true) : IQuery<IReadOnlyList<CustomerProfitabilityItemDto>>, IFinanceRequest;
