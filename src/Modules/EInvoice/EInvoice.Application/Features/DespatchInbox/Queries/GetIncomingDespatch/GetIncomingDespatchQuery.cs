using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.DespatchInbox.Dtos;

namespace EInvoice.Application.Features.DespatchInbox.Queries.GetIncomingDespatch;

public record GetIncomingDespatchQuery(Guid Id) : IQuery<IncomingDespatchDto>, IEInvoiceRequest;
