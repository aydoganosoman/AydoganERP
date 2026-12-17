using EInvoice.Domain;

namespace EInvoice.Application.Inbox;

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

/// <summary>Where the company's inbox sync stands; all null before its first run.</summary>
public record InboxSyncDto(DateTime? LastSyncedAt, DateTime? NextSyncAt, DateTime? SyncedUntil, int Failures, string? LastError)
{
    public static InboxSyncDto From(InboxSync? s) =>
        s is null
            ? new InboxSyncDto(null, null, null, 0, null)
            : new InboxSyncDto(s.LastSyncedAt, s.NextSyncAt, s.SyncedUntil, s.Failures, s.LastError);
}

/// <param name="Issued">False when the purchase invoice was kept as a draft, or had been recorded before.</param>
public record PurchaseRecordResult(Guid PurchaseInvoiceId, bool Issued, IReadOnlyList<string> Problems, IncomingInvoiceDto Invoice);
