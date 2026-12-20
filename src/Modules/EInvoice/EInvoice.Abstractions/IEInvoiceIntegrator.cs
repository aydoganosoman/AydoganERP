using Finance.Contracts;
using TenantManagement.Contracts;

namespace EInvoice.Abstractions;

/// <summary>
/// One private integrator (özel entegratör). Each one is registered once and serves every company that chose it;
/// the company's account arrives with each call and must never be logged.
/// </summary>
/// <remarks>
/// Throw <see cref="IntegratorRejectedException"/> when the integrator refused the document itself: sending it
/// again cannot help. Any other exception is treated as temporary and the call is retried later.
/// </remarks>
public interface IEInvoiceIntegrator
{
    /// <summary>Matches <see cref="EInvoiceCredentials.ProviderKey"/>, e.g. "mysoft".</summary>
    string ProviderKey { get; }

    /// <summary>Sends the document under its own number and ETTN, issued by <paramref name="seller"/>.</summary>
    Task<SendResult> SendAsync(EInvoiceCredentials account, InvoiceDocument document, SellerParty seller,
        CancellationToken cancellationToken);

    /// <summary>Sends an e-despatch advice (e-irsaliye) under its own number and ETTN.</summary>
    Task<SendResult> SendDespatchAsync(EInvoiceCredentials account, DespatchDocument document, SellerParty seller,
        CancellationToken cancellationToken);

    /// <summary>Returns null when the integrator does not know the ETTN.</summary>
    Task<DocumentStatus?> GetStatusAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken);

    /// <summary>The document as the buyer sees it. Throws <see cref="IntegratorRejectedException"/> when it is unknown.</summary>
    Task<DocumentFile> GetPdfAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken);

    /// <summary>
    /// Cancels a sent e-archive invoice at GİB. Throws <see cref="IntegratorRejectedException"/> when the integrator
    /// refuses it, for example because the cancellation period has passed, or cannot cancel e-archive invoices.
    /// </summary>
    Task CancelEArchiveAsync(EInvoiceCredentials account, Guid ettn, DateTime cancelledAtUtc, CancellationToken cancellationToken);

    /// <summary>GİB's registry entry for a tax number; null when it is not an e-invoice taxpayer.</summary>
    Task<TaxpayerInfo?> FindTaxpayerAsync(EInvoiceCredentials account, string taxNumber, CancellationToken cancellationToken);

    /// <summary>
    /// One page of the e-invoices the company received in a period. Pass the returned
    /// <see cref="InboxPage.NextCursor"/> back for the next page; it is null on the last one.
    /// </summary>
    Task<InboxPage> ListInboxAsync(EInvoiceCredentials account, InboxQuery query, CancellationToken cancellationToken);

    /// <summary>A received invoice's current state; null when the integrator does not know the ETTN.</summary>
    Task<InboxStatus?> GetInboxStatusAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken);

    /// <summary>A received invoice as its seller issued it. Throws <see cref="IntegratorRejectedException"/> when it is unknown.</summary>
    Task<DocumentFile> GetInboxPdfAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken);

    /// <summary>A received invoice's UBL-TR XML. Throws <see cref="IntegratorRejectedException"/> when it is unknown.</summary>
    Task<DocumentFile> GetInboxUblAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken);

    /// <summary>
    /// Accepts or rejects a received commercial invoice. Throws <see cref="IntegratorRejectedException"/> when the
    /// integrator or GİB refuses the answer, for instance after the answer period.
    /// </summary>
    Task AnswerInboxAsync(EInvoiceCredentials account, Guid ettn, InboxAnswer answer, string? reason,
        CancellationToken cancellationToken);

    /// <summary>Tells the integrator these invoices were taken into the ERP, so they no longer show as new.</summary>
    Task MarkInboxTakenAsync(EInvoiceCredentials account, IReadOnlyCollection<Guid> ettns, CancellationToken cancellationToken);

    /// <summary>One page of the e-despatch advices the company received in a period; paged like <see cref="ListInboxAsync"/>.</summary>
    Task<DespatchInboxPage> ListDespatchInboxAsync(EInvoiceCredentials account, InboxQuery query, CancellationToken cancellationToken);

    /// <summary>A received despatch as its sender issued it. Throws <see cref="IntegratorRejectedException"/> when it is unknown.</summary>
    Task<DocumentFile> GetDespatchInboxPdfAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken);

    /// <summary>A received despatch's UBL-TR XML. Throws <see cref="IntegratorRejectedException"/> when it is unknown.</summary>
    Task<DocumentFile> GetDespatchInboxUblAsync(EInvoiceCredentials account, Guid ettn, CancellationToken cancellationToken);

    /// <summary>
    /// Sends the receipt advice (irsaliye yanıtı) for a received despatch; the integrator writes and numbers its UBL.
    /// Returns the integrator's reference of it, if it gives one. Throws <see cref="IntegratorRejectedException"/>
    /// when the integrator or GİB refuses it.
    /// </summary>
    Task<string?> SendReceiptAdviceAsync(EInvoiceCredentials account, ReceiptAdvice advice, CancellationToken cancellationToken);
}

public record DespatchInboxPage(IReadOnlyList<DespatchInboxItem> Items, string? NextCursor);

/// <param name="ReceivedAt">When the integrator received it, in UTC.</param>
public record DespatchInboxItem(
    Guid Ettn,
    string DocumentNumber,
    DateOnly IssueDate,
    DateTime ReceivedAt,
    string SenderTaxNumber,
    string SenderName,
    DespatchInboxState State,
    string? ProviderStatus);

public enum DespatchInboxState
{
    AwaitingReceipt = 1,
    Answered = 2,
    Cancelled = 3
}

/// <summary>What the company says it received of a despatch, line by line.</summary>
/// <param name="CompanyTaxNumber">The answering company's VKN, for integrator accounts that serve several companies.</param>
public record ReceiptAdvice(
    Guid DespatchEttn,
    string DespatchNumber,
    Guid LocalId,
    DateTime IssuedAtUtc,
    DateTime DeliveredAtUtc,
    string? Note,
    string? CompanyTaxNumber,
    IReadOnlyList<ReceiptAdviceLine> Lines);

/// <param name="LineId">The despatch line's ID, as its UBL gives it.</param>
public record ReceiptAdviceLine(
    string LineId,
    string ItemName,
    string UnitCode,
    decimal ReceivedQuantity,
    decimal RejectedQuantity,
    decimal ShortQuantity,
    decimal OversupplyQuantity,
    string? RejectReason);

/// <summary>Invoices that reached the integrator between <paramref name="ReceivedFrom"/> and <paramref name="ReceivedTo"/> (UTC).</summary>
/// <param name="Cursor">Null for the first page; otherwise the <see cref="InboxPage.NextCursor"/> of the previous one.</param>
/// <param name="CompanyTaxNumber">The receiving company's VKN, for integrator accounts that serve several companies.</param>
public record InboxQuery(DateTime ReceivedFrom, DateTime ReceivedTo, string? Cursor, string? CompanyTaxNumber = null);

public record InboxPage(IReadOnlyList<InboxItem> Items, string? NextCursor);

/// <summary>One received invoice as the integrator lists it.</summary>
/// <param name="Profile">GİB's profile code, e.g. TICARIFATURA or TEMELFATURA.</param>
/// <param name="InvoiceTypeCode">GİB's invoice type code, e.g. SATIS or IADE.</param>
/// <param name="ReceivedAt">When the integrator received it, in UTC.</param>
public record InboxItem(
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
    InboxStatus Status);

public enum InboxState
{
    /// <summary>Received; nothing is expected from the company.</summary>
    Received = 1,

    /// <summary>A commercial invoice waiting for the company to accept or reject it.</summary>
    AwaitingAnswer = 2,

    Accepted = 3,
    Rejected = 4,
    Cancelled = 5
}

/// <param name="ProviderStatus">The integrator's own status text, kept for support.</param>
public record InboxStatus(InboxState State, string? ProviderStatus, string? Detail);

public enum InboxAnswer
{
    Accept = 1,
    Reject = 2
}

/// <summary>
/// The issuing company as it is printed on the document. Read when the document is sent; fields the company
/// has not filled in are null, and integrators that need them refuse the document with a message that says so.
/// </summary>
public record SellerParty(
    string Name,
    string? TaxNumber,
    string? TaxOffice,
    string? City,
    string? District,
    string? AddressLine,
    string? Email,
    string? Phone,
    string? Website,
    string? MersisNo,
    string? TradeRegisterNo);

/// <param name="ProviderReference">The integrator's own id for the document, when it gives one.</param>
public record SendResult(string? ProviderReference, string? Message);

public enum DocumentState
{
    /// <summary>Accepted by the integrator, not yet through GİB.</summary>
    Processing = 1,

    /// <summary>Delivered to GİB, or for e-archive reported; the buyer may still answer.</summary>
    Delivered = 2,

    /// <summary>The buyer accepted a commercial invoice.</summary>
    Accepted = 3,

    /// <summary>The buyer or GİB rejected it.</summary>
    Rejected = 4,

    /// <summary>The integrator or GİB failed it; it needs attention.</summary>
    Failed = 5,

    Cancelled = 6
}

/// <param name="ProviderStatus">The integrator's own status text, kept for support.</param>
public record DocumentStatus(DocumentState State, string? ProviderStatus, string? Detail);

public record DocumentFile(byte[] Content, string ContentType, string FileName);

/// <param name="Aliases">Inbox (PK) aliases to address an e-invoice to.</param>
/// <param name="DespatchAliases">Those for e-despatches, where the integrator tells them apart; null where it does not.</param>
public record TaxpayerInfo(string TaxNumber, string Name, IReadOnlyList<string> Aliases, IReadOnlyList<string>? DespatchAliases = null);

/// <summary>The integrator refused the request for a reason that retrying will not change.</summary>
public class IntegratorRejectedException : Exception
{
    public IntegratorRejectedException(string message) : base(message)
    {
    }
}

/// <summary>The integrator could not be reached or answered with an error; the call may work later.</summary>
public class IntegratorUnavailableException : Exception
{
    public IntegratorUnavailableException(string message, Exception? innerException = null) : base(message, innerException)
    {
    }
}

/// <summary>
/// An integrator that hands over the receipt advices (irsaliye yanıtı) receivers sent for the company's own
/// despatches. Optional: an integrator whose API does not offer them leaves it out, and only the despatch's status
/// is known then.
/// </summary>
public interface IDespatchAnswerReader
{
    /// <summary>The answers received for the despatch with this ETTN, oldest first; empty while there are none.</summary>
    Task<IReadOnlyList<DespatchAnswer>> GetDespatchAnswersAsync(EInvoiceCredentials account, Guid despatchEttn,
        CancellationToken cancellationToken);
}

/// <summary>A receiver's receipt advice for an outgoing despatch, as its UBL-TR ReceiptAdvice gives it.</summary>
/// <param name="IssuedAt">When the receiver wrote it, in UTC.</param>
/// <param name="DeliveredAt">When the receiver says the goods arrived, in UTC.</param>
public record DespatchAnswer(
    string? Number,
    Guid? Ettn,
    DateTime IssuedAt,
    DateTime? DeliveredAt,
    string? Note,
    IReadOnlyList<DespatchAnswerLine> Lines);

/// <param name="LineId">The despatch line it answers, by the line's ID on the despatch.</param>
public record DespatchAnswerLine(
    string LineId,
    string ItemName,
    string UnitCode,
    decimal ReceivedQuantity,
    decimal RejectedQuantity,
    decimal ShortQuantity,
    decimal OversupplyQuantity,
    string? RejectReason);
