using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;

namespace Finance.Application.Features.Invoices.Queries.ListInvoices;

/// <summary>Invoices newest first, then by number, with where each stands at GİB.</summary>
public record ListInvoicesQuery(InvoiceListFilter Filter, int Page = 1, int PageSize = 20)
    : IQuery<PagedResult<InvoiceSummaryDto>>, IFinanceRequest;
