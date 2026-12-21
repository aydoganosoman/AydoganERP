using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Commands.SendInvoice;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Commands.BulkSendInvoices;

/// <summary>
/// Queues each invoice as <see cref="SendInvoiceCommand"/> would, one by one: an invoice that cannot go (a draft,
/// a paper invoice, one already sent) is skipped with the reason and the others still go.
/// </summary>
public record BulkSendInvoicesCommand(IReadOnlyList<Guid> InvoiceIds) : ICommand<BulkSendResult>;
