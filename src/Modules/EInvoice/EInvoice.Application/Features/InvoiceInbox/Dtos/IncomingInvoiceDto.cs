using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.InvoiceInbox.Dtos;

public record IncomingInvoiceDto(
    Guid Id,
    Guid Ettn,
    string DocumentNumber,
    string Profile,
    string? InvoiceTypeCode,
    DateOnly IssueDate,
    DateTime ReceivedAt,
    string SenderTaxNumber,
    string SenderName,
    string Currency,
    decimal? ExchangeRate,
    decimal TaxExclusiveAmount,
    decimal TaxTotal,
    decimal PayableAmount,
    IncomingInvoiceStatus Status,
    string? ProviderStatus,
    string? Detail,
    string ProviderKey,
    DateTime? AnswerDeadline,
    DateTime? AnsweredAt,
    string? AnswerReason,
    bool CanAnswer,
    DateTime LastSyncedAt,
    Guid? PurchaseInvoiceId)
{
    public static IncomingInvoiceDto From(IncomingInvoice i, DateTime now) =>
        new(i.Id, i.Ettn, i.DocumentNumber, i.Profile, i.InvoiceTypeCode, i.IssueDate, i.ReceivedAt, i.SenderTaxNumber,
            i.SenderName, i.Currency, i.ExchangeRate, i.TaxExclusiveAmount, i.TaxTotal, i.PayableAmount, i.Status,
            i.ProviderStatus, i.Detail, i.ProviderKey, i.AnswerDeadline, i.AnsweredAt, i.AnswerReason, i.CanAnswer(now),
            i.LastSyncedAt, i.PurchaseInvoiceId);
}
