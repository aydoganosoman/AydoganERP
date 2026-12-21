using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Dtos;

namespace Finance.Application.Features.Invoices.Commands.IssueInvoice;

/// <summary>
/// Outgoing invoices take the next number of the company's series for their document type.
/// Incoming invoices keep the supplier's number, which the caller must give.
/// </summary>
public record IssueInvoiceCommand(Guid Id, string? DocumentNumber = null) : ICommand<InvoiceDto>, IFinanceRequest;
