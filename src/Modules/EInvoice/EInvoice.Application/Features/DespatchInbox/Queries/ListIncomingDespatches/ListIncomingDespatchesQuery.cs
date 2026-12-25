using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.DespatchInbox.Dtos;
using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.DespatchInbox.Queries.ListIncomingDespatches;

/// <param name="Search">Matches the document number, the sender's name or tax number.</param>
/// <param name="ReceivedFrom">Received at or after; <paramref name="ReceivedTo"/> is exclusive.</param>
public record ListIncomingDespatchesQuery(IncomingDespatchStatus? Status, string? Search, int Page = 1, int PageSize = 20,
    DateTime? ReceivedFrom = null, DateTime? ReceivedTo = null) : IQuery<PagedResult<IncomingDespatchDto>>, IEInvoiceRequest;
