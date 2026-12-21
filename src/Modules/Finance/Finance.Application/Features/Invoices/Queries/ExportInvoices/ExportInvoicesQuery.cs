using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Common;

namespace Finance.Application.Features.Invoices.Queries.ExportInvoices;

/// <summary>Every invoice the filter finds, as a CSV file Turkish Excel opens.</summary>
public record ExportInvoicesQuery(InvoiceListFilter Filter) : IQuery<ExportFile>, IFinanceRequest;
