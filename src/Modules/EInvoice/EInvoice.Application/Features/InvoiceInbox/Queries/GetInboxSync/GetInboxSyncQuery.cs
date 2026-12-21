using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.GetInboxSync;

public record GetInboxSyncQuery : IQuery<InboxSyncDto>, IEInvoiceRequest;
