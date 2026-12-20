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
/// <param name="DespatchError">Why the despatch inbox could not be read last time; invoices are read regardless.</param>
public record InboxSyncDto(DateTime? LastSyncedAt, DateTime? NextSyncAt, DateTime? SyncedUntil, int Failures, string? LastError,
    string? DespatchError = null)
{
    public static InboxSyncDto From(InboxSync? s) =>
        s is null
            ? new InboxSyncDto(null, null, null, 0, null)
            : new InboxSyncDto(s.LastSyncedAt, s.NextSyncAt, s.SyncedUntil, s.Failures, s.LastError, s.DespatchError);
}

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
    bool CanAnswer)
{
    public static IncomingDespatchDto From(IncomingDespatch d, DateTime now) => new(d.Id, d.ProviderKey, d.Ettn, d.DocumentNumber,
        d.IssueDate, d.ReceivedAt, d.SenderTaxNumber, d.SenderName, d.Status, d.ProviderStatus, d.AnsweredAt, d.DeliveredAt,
        d.ReceiptNote, d.Status == IncomingDespatchStatus.AwaitingReceipt);
}

/// <summary>One line of a receipt advice; a despatch line not given was received in full.</summary>
public record ReceiptLineInput(
    string LineId,
    decimal ReceivedQuantity,
    decimal RejectedQuantity = 0,
    decimal ShortQuantity = 0,
    decimal OversupplyQuantity = 0,
    string? RejectReason = null);

/// <param name="Issued">False when the purchase invoice was kept as a draft, or had been recorded before.</param>
public record PurchaseRecordResult(Guid PurchaseInvoiceId, bool Issued, IReadOnlyList<string> Problems, IncomingInvoiceDto Invoice);

public record PurchasePreviewSupplier(string? TaxNumber, string? Name, string? TaxOffice, string? City, string? District,
    string? AddressLine, string? Email, string? Phone);

public record PurchasePreviewLine(int LineNumber, string? ProductCode, string Description, string UnitCode, decimal Quantity,
    decimal UnitPrice, Guid? ProductId, bool NoProduct);

public record PurchasePreview(PurchasePreviewSupplier Supplier, IReadOnlyList<PurchasePreviewLine> Lines);
