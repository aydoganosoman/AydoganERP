using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Dashboard.Dtos;

namespace EInvoice.Application.Features.Dashboard.Queries.GetDashboardSummary;

/// <summary>
/// The dashboard of the company in the caller's token. It lives here because this module already reads Finance
/// through Finance.Contracts; Finance knows nothing of e-documents.
/// </summary>
public record GetDashboardSummaryQuery : IQuery<DashboardSummaryDto>, IEInvoiceRequest;
