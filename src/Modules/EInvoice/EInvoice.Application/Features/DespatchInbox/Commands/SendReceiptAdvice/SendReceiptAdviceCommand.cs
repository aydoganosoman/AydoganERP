using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.DespatchInbox.Dtos;

namespace EInvoice.Application.Features.DespatchInbox.Commands.SendReceiptAdvice;

/// <summary>Answers a received despatch with a receipt advice; lines left out were received in full.</summary>
public record SendReceiptAdviceCommand(Guid Id, DateTime DeliveredAt, string? Note, IReadOnlyList<ReceiptLineInput>? Lines)
    : ICommand<IncomingDespatchDto>;
