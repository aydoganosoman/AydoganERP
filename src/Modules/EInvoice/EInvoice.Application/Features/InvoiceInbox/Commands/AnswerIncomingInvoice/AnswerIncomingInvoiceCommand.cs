using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.InvoiceInbox.Dtos;

namespace EInvoice.Application.Features.InvoiceInbox.Commands.AnswerIncomingInvoice;

/// <summary>Accepts or rejects a received commercial invoice; a rejection needs a reason.</summary>
public record AnswerIncomingInvoiceCommand(Guid Id, InboxAnswer Answer, string? Reason) : ICommand<IncomingInvoiceDto>;
