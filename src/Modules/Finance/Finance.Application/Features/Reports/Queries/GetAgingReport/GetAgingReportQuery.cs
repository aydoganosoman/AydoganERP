using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Reports.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Reports.Queries.GetAgingReport;

public sealed record GetAgingReportQuery(
    InvoiceType InvoiceType = InvoiceType.Outgoing,
    Guid? CustomerId = null,
    string? Currency = null,
    DateOnly? AsOf = null
) : IQuery<AgingReportDto>, IFinanceRequest;
