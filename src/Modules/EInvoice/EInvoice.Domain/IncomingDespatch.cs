using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Domain.Enums;

namespace EInvoice.Domain;

/// <summary>
/// An e-despatch advice another company sent to this one, as its integrator lists it. The inbox sync creates and
/// refreshes it; the document stays with the integrator. The company answers it with a receipt advice that says
/// what it received, rejected, missed or got too much of.
/// </summary>
public class IncomingDespatch : ICompanyEntity
{
    private IncomingDespatch() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }

    /// <summary>The integrator it arrived through; the document can only be fetched from there.</summary>
    public string ProviderKey { get; private set; } = null!;

    public Guid Ettn { get; private set; }
    public string DocumentNumber { get; private set; } = null!;
    public DateOnly IssueDate { get; private set; }
    public DateTime ReceivedAt { get; private set; }
    public string SenderTaxNumber { get; private set; } = null!;
    public string SenderName { get; private set; } = null!;

    public IncomingDespatchStatus Status { get; private set; }
    public string? ProviderStatus { get; private set; }

    public DateTime? AnsweredAt { get; private set; }

    /// <summary>When the company says the goods arrived, as written into its receipt advice.</summary>
    public DateTime? DeliveredAt { get; private set; }

    public string? ReceiptNote { get; private set; }

    /// <summary>The integrator's reference of the receipt advice, for support.</summary>
    public string? ReceiptReference { get; private set; }

    /// <summary>The warehouse receipt voucher created from this incoming despatch, if any.</summary>
    public Guid? StockVoucherId { get; private set; }

    public DateTime FirstSeenAt { get; private set; }
    public DateTime LastSyncedAt { get; private set; }

    public static IncomingDespatch Receive(string providerKey, Guid ettn, string documentNumber, DateOnly issueDate,
        DateTime receivedAt, string senderTaxNumber, string senderName, IncomingDespatchStatus status, string? providerStatus,
        DateTime now)
    {
        Guard.Against(string.IsNullOrWhiteSpace(providerKey), "Entegratör gerekli.");
        Guard.Against(ettn == Guid.Empty, "ETTN gerekli.");
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Belge numarası gerekli.");

        var despatch = new IncomingDespatch { Id = Guid.CreateVersion7(), ProviderKey = providerKey, Ettn = ettn, FirstSeenAt = now };
        despatch.Refresh(documentNumber, issueDate, receivedAt, senderTaxNumber, senderName, now);
        despatch.Status = status;
        despatch.ProviderStatus = Truncate(providerStatus, 200);
        return despatch;
    }

    public void Refresh(string documentNumber, DateOnly issueDate, DateTime receivedAt, string senderTaxNumber,
        string senderName, DateTime now)
    {
        DocumentNumber = Truncate(documentNumber.Trim(), 50)!;
        IssueDate = issueDate;
        ReceivedAt = receivedAt;
        SenderTaxNumber = Truncate(senderTaxNumber.Trim(), 11)!;
        SenderName = Truncate(senderName.Trim(), 500)!;
        LastSyncedAt = now;
    }

    /// <summary>
    /// Takes the integrator's status, except that it does not take back a receipt advice sent from here that the
    /// integrator does not show yet. A cancellation always wins.
    /// </summary>
    public void ApplyStatus(IncomingDespatchStatus status, string? providerStatus, DateTime now)
    {
        LastSyncedAt = now;
        if (Status == IncomingDespatchStatus.Cancelled
            || (Status == IncomingDespatchStatus.Answered && status == IncomingDespatchStatus.AwaitingReceipt))
        {
            return;
        }

        Status = status;
        ProviderStatus = Truncate(providerStatus, 200);
    }

    /// <summary>Checked before the receipt advice goes to the integrator.</summary>
    public void EnsureCanAnswer(DateTime deliveredAt, DateTime now)
    {
        if (Status != IncomingDespatchStatus.AwaitingReceipt)
        {
            throw new DomainException(Status == IncomingDespatchStatus.Answered
                ? "Bu irsaliye için zaten bir irsaliye yanıtı gönderildi."
                : "İptal edilmiş bir irsaliye yanıtlanmaz.");
        }

        Guard.Against(deliveredAt > now.AddMinutes(5), "Mallar gelecekte teslim alınmış olamaz.");
        Guard.Against(DateOnly.FromDateTime(deliveredAt.AddHours(3)) < IssueDate,
            "Mallar irsaliye düzenlenmeden önce teslim alınmış olamaz.");
    }

    public void RecordReceipt(DateTime deliveredAt, string? note, string? reference, DateTime now)
    {
        EnsureCanAnswer(deliveredAt, now);
        Status = IncomingDespatchStatus.Answered;
        DeliveredAt = deliveredAt;
        ReceiptNote = Truncate(note?.Trim(), 500);
        ReceiptReference = Truncate(reference, 100);
        AnsweredAt = now;
    }

    public void LinkStockReceipt(Guid voucherId)
    {
        Guard.Against(Status == IncomingDespatchStatus.Cancelled, "İptal edilmiş irsaliyeden mal kabul yapılamaz.");
        Guard.Against(voucherId == Guid.Empty, "Stok fişi gerekli.");
        StockVoucherId = voucherId;
    }

    private static string? Truncate(string? value, int length) => value is { } text && text.Length > length ? text[..length] : value;
}
