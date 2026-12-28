using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProductReport;

public sealed record GetCustomerProductReportQuery(
    Guid CustomerId,
    CustomerProductReportType ReportType = CustomerProductReportType.Sold,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Currency = null,
    Guid? WarehouseId = null,
    string? SortBy = null,
    bool SortDesc = true,
    int Page = 1,
    int PageSize = 20) : IQuery<PagedResult<CustomerProductReportItemDto>>, IFinanceRequest;
