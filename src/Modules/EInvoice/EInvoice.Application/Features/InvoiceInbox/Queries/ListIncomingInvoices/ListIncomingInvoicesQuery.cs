using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;
using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.ListIncomingInvoices;

/// <param name="Search">Matches the document number, the sender's name or tax number.</param>
/// <param name="ReceivedFrom">Inclusive, UTC.</param>
/// <param name="ReceivedTo">Exclusive, UTC.</param>
public record ListIncomingInvoicesQuery(IncomingInvoiceStatus? Status, string? Search, DateTime? ReceivedFrom,
    DateTime? ReceivedTo, int Page = 1, int PageSize = 20) : IQuery<PagedResult<IncomingInvoiceDto>>, IEInvoiceRequest;
