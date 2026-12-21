using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetIncomingInvoice;

public record GetIncomingInvoiceQuery(Guid Id) : IQuery<IncomingInvoiceDto>, IEInvoiceRequest;
