using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace EInvoice.Domain;

public enum IncomingInvoiceStatus
{
    /// <summary>Received; nothing is expected from the company.</summary>
    Received = 1,

    /// <summary>A commercial invoice the company has yet to accept or reject.</summary>
    AwaitingAnswer = 2,

    Accepted = 3,
    Rejected = 4,

    /// <summary>The seller cancelled it, or GİB did.</summary>
    Cancelled = 5
}

/// <summary>
/// An e-invoice another company sent to this one, as its integrator lists it. Created by the inbox sync and kept
/// up to date by it; the document itself stays with the integrator and is fetched when someone asks for it.
/// </summary>
public class IncomingInvoice : ICompanyEntity
{
    public const string CommercialProfile = "TICARIFATURA";

    /// <summary>GİB gives the buyer this long after receipt to answer a commercial invoice.</summary>
    public static readonly TimeSpan AnswerPeriod = TimeSpan.FromDays(8);

    private IncomingInvoice() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }

    /// <summary>The integrator it arrived through; the document can only be fetched from there.</summary>
    public string ProviderKey { get; private set; } = null!;

    public Guid Ettn { get; private set; }
    public string DocumentNumber { get; private set; } = null!;
    public string Profile { get; private set; } = null!;
    public string? InvoiceTypeCode { get; private set; }
    public DateOnly IssueDate { get; private set; }
    public DateTime ReceivedAt { get; private set; }
    public string SenderTaxNumber { get; private set; } = null!;
    public string SenderName { get; private set; } = null!;
    public string Currency { get; private set; } = null!;
    public decimal? ExchangeRate { get; private set; }
    public decimal TaxExclusiveAmount { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal PayableAmount { get; private set; }

    public IncomingInvoiceStatus Status { get; private set; }
    public string? ProviderStatus { get; private set; }
    public string? Detail { get; private set; }

    /// <summary>Set when this company answered it from the ERP.</summary>
    public DateTime? AnsweredAt { get; private set; }

    public string? AnswerReason { get; private set; }

    /// <summary>When the sync first saw it.</summary>
    public DateTime FirstSeenAt { get; private set; }

    public DateTime LastSyncedAt { get; private set; }

    /// <summary>The purchase invoice Finance recorded for it, once someone has recorded one.</summary>
    public Guid? PurchaseInvoiceId { get; private set; }

    /// <summary>A rejected or cancelled invoice owes nothing, so it is not recorded as a purchase.</summary>
    public void EnsureCanRecordPurchase()
    {
        if (Status is IncomingInvoiceStatus.Rejected or IncomingInvoiceStatus.Cancelled)
        {
            throw new DomainException($"A {Status.ToString().ToLowerInvariant()} invoice is not recorded as a purchase.");
        }
    }

    public void LinkPurchase(Guid purchaseInvoiceId)
    {
        if (PurchaseInvoiceId is { } existing && existing != purchaseInvoiceId)
        {
            throw new DomainException("A purchase invoice is already recorded for this invoice.");
        }

        PurchaseInvoiceId = purchaseInvoiceId;
    }

    public bool IsCommercial => string.Equals(Profile, CommercialProfile, StringComparison.OrdinalIgnoreCase);

    public DateTime? AnswerDeadline => IsCommercial ? ReceivedAt + AnswerPeriod : null;

    public bool CanAnswer(DateTime now) => Status == IncomingInvoiceStatus.AwaitingAnswer && now <= AnswerDeadline;

    public static IncomingInvoice Receive(string providerKey, Guid ettn, string documentNumber, string profile,
        string? invoiceTypeCode, DateOnly issueDate, DateTime receivedAt, string senderTaxNumber, string senderName,
        string currency, decimal? exchangeRate, decimal taxExclusiveAmount, decimal taxTotal, decimal payableAmount,
        IncomingInvoiceStatus status, string? providerStatus, string? detail, DateTime now)
    {
        Guard.Against(string.IsNullOrWhiteSpace(providerKey), "An integrator is required.");
        Guard.Against(ettn == Guid.Empty, "An ETTN is required.");
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "A document number is required.");

        var invoice = new IncomingInvoice
        {
            Id = Guid.CreateVersion7(),
            ProviderKey = providerKey,
            Ettn = ettn,
            FirstSeenAt = now
        };
        invoice.Refresh(documentNumber, profile, invoiceTypeCode, issueDate, receivedAt, senderTaxNumber, senderName,
            currency, exchangeRate, taxExclusiveAmount, taxTotal, payableAmount, now);
        invoice.Status = invoice.Normalize(status);
        invoice.ProviderStatus = Truncate(providerStatus, 200);
        invoice.Detail = Truncate(detail, 1000);
        return invoice;
    }

    /// <summary>The integrator's latest listing of it.</summary>
    public void Refresh(string documentNumber, string profile, string? invoiceTypeCode, DateOnly issueDate,
        DateTime receivedAt, string senderTaxNumber, string senderName, string currency, decimal? exchangeRate,
        decimal taxExclusiveAmount, decimal taxTotal, decimal payableAmount, DateTime now)
    {
        DocumentNumber = Truncate(documentNumber.Trim(), 50)!;
        Profile = Truncate(profile.Trim().ToUpperInvariant(), 50)!;
        InvoiceTypeCode = Truncate(invoiceTypeCode?.Trim().ToUpperInvariant(), 50);
        IssueDate = issueDate;
        ReceivedAt = receivedAt;
        SenderTaxNumber = Truncate(senderTaxNumber.Trim(), 11)!;
        SenderName = Truncate(senderName.Trim(), 500)!;
        Currency = Truncate(string.IsNullOrWhiteSpace(currency) ? "TRY" : currency.Trim().ToUpperInvariant(), 3)!;
        ExchangeRate = exchangeRate is > 0 ? exchangeRate : null;
        TaxExclusiveAmount = taxExclusiveAmount;
        TaxTotal = taxTotal;
        PayableAmount = payableAmount;
        LastSyncedAt = now;
    }

    /// <summary>
    /// Takes the integrator's status unless it would undo something already settled: an answer the integrator has
    /// not caught up with yet, for instance, stays.
    /// </summary>
    public void ApplyStatus(IncomingInvoiceStatus status, string? providerStatus, string? detail, DateTime now)
    {
        LastSyncedAt = now;
        var next = Normalize(status);
        if (IsSettled() && next != IncomingInvoiceStatus.Cancelled)
        {
            if (next == Status)
            {
                ProviderStatus = Truncate(providerStatus, 200);
                Detail = Truncate(detail, 1000);
            }

            return;
        }

        Status = next;
        ProviderStatus = Truncate(providerStatus, 200);
        Detail = Truncate(detail, 1000);
    }

    /// <summary>Checked before the answer goes to the integrator.</summary>
    public void EnsureCanAnswer(bool accepted, string? reason, DateTime now)
    {
        if (!CanAnswer(now))
        {
            throw new DomainException(Status == IncomingInvoiceStatus.AwaitingAnswer
                ? "The answer period of this invoice has ended."
                : "Only a commercial invoice that awaits an answer can be accepted or rejected.");
        }

        Guard.Against(!accepted && string.IsNullOrWhiteSpace(reason), "A rejection needs a reason.");
    }

    /// <summary>Records an answer the integrator has taken.</summary>
    public void RecordAnswer(bool accepted, string? reason, DateTime now)
    {
        EnsureCanAnswer(accepted, reason, now);

        Status = accepted ? IncomingInvoiceStatus.Accepted : IncomingInvoiceStatus.Rejected;
        AnswerReason = Truncate(reason?.Trim(), 500);
        AnsweredAt = now;
        Detail = null;
    }

    private bool IsSettled() => Status is IncomingInvoiceStatus.Accepted or IncomingInvoiceStatus.Rejected
        or IncomingInvoiceStatus.Cancelled;

    /// <summary>Only commercial invoices are answered; for others an "accepted" status means nothing more than received.</summary>
    private IncomingInvoiceStatus Normalize(IncomingInvoiceStatus status) =>
        IsCommercial || status is IncomingInvoiceStatus.Cancelled ? status : IncomingInvoiceStatus.Received;

    private static string? Truncate(string? value, int length) => value is { } text && text.Length > length ? text[..length] : value;
}
