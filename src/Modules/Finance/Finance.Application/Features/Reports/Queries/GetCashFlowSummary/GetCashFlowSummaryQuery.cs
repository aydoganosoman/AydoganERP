using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Reports.Dtos;

namespace Finance.Application.Features.Reports.Queries.GetCashFlowSummary;

public sealed record GetCashFlowSummaryQuery(DateOnly? From = null, DateOnly? To = null, DateOnly? AsOf = null)
    : IQuery<CashFlowSummaryDto>,
        IFinanceRequest;
