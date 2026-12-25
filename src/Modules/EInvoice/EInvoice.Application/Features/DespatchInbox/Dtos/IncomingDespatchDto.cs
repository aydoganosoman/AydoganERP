using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.DespatchInbox.Dtos;

public record IncomingDespatchDto(
    Guid Id,
    string ProviderKey,
    Guid Ettn,
    string DocumentNumber,
    DateOnly IssueDate,
    DateTime ReceivedAt,
    string SenderTaxNumber,
    string SenderName,
    IncomingDespatchStatus Status,
    string? ProviderStatus,
    DateTime? AnsweredAt,
    DateTime? DeliveredAt,
    string? ReceiptNote,
    bool CanAnswer,
    Guid? StockVoucherId = null)
{
    public static IncomingDespatchDto From(IncomingDespatch d, DateTime now) => new(d.Id, d.ProviderKey, d.Ettn, d.DocumentNumber,
        d.IssueDate, d.ReceivedAt, d.SenderTaxNumber, d.SenderName, d.Status, d.ProviderStatus, d.AnsweredAt, d.DeliveredAt,
        d.ReceiptNote, d.Status == IncomingDespatchStatus.AwaitingReceipt, d.StockVoucherId);
}
