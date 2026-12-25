using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Reports.Dtos;

public sealed record AgingBucketTotals(
    decimal Current,
    decimal Days1To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Days90Plus,
    decimal Total);

public sealed record AgingCustomerRowDto(
    Guid? CustomerId,
    string? CustomerName,
    string Currency,
    decimal Current,
    decimal Days1To30,
    decimal Days31To60,
    decimal Days61To90,
    decimal Days90Plus,
    decimal Total,
    decimal TotalTry,
    int OpenInvoiceCount);

public sealed record AgingReportDto(
    InvoiceType InvoiceType,
    DateOnly AsOf,
    AgingBucketTotals SummaryTry,
    IReadOnlyList<AgingCustomerRowDto> Rows);
