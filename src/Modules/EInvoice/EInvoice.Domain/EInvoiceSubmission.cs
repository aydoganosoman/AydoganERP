using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace EInvoice.Domain;

public enum SubmissionStatus
{
    /// <summary>Waiting to be sent, or to be sent again after a temporary failure.</summary>
    Queued = 1,

    /// <summary>The integrator has it; GİB has not confirmed it yet.</summary>
    Processing = 2,

    Delivered = 3,
    Accepted = 4,
    Rejected = 5,

    /// <summary>The integrator or GİB refused it, or sending kept failing. Needs a person.</summary>
    Failed = 6,

    Cancelled = 7
}

/// <summary>
/// The journey of one issued invoice to its integrator and GİB. There is one per invoice: retries reuse it,
/// and the ETTN never changes, so a resend after a lost answer is recognised rather than duplicated.
/// </summary>
public class EInvoiceSubmission : ICompanyEntity
{
    public const int MaxSendAttempts = 8;

    /// <summary>How long the status is followed after sending; later checks are manual.</summary>
    public static readonly TimeSpan StatusFollowUp = TimeSpan.FromDays(10);

    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromHours(1);
    private static readonly TimeSpan MaxPollDelay = TimeSpan.FromHours(6);

    private EInvoiceSubmission() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid InvoiceId { get; private set; }
    public string ProviderKey { get; private set; } = null!;
    public Guid Ettn { get; private set; }
    public string DocumentNumber { get; private set; } = null!;

    /// <summary>
    /// 1 = e-invoice, 2 = e-archive, 3 = e-despatch; same values as Finance.Contracts.EDocumentKind. For an
    /// e-despatch <see cref="InvoiceId"/> holds the despatch's id.
    /// </summary>
    public int DocumentKind { get; private set; }

    /// <summary>Commercial e-invoices wait for the buyer's answer after delivery.</summary>
    public bool AwaitsBuyerAnswer { get; private set; }

    public SubmissionStatus Status { get; private set; }
    public string? ProviderStatus { get; private set; }
    public string? ProviderReference { get; private set; }

    /// <summary>Why it failed or was rejected, for the person who has to fix it.</summary>
    public string? Detail { get; private set; }

    public int SendAttempts { get; private set; }
    public int StatusChecks { get; private set; }

    /// <summary>When the worker should next send or check it; null when nothing is scheduled.</summary>
    public DateTime? NextAttemptAt { get; private set; }

    /// <summary>Set while a worker holds it, so two instances do not send it twice.</summary>
    public DateTime? LeasedUntil { get; private set; }

    public DateTime QueuedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? LastCheckedAt { get; private set; }

    public bool IsSent => SentAt.HasValue;

    public static EInvoiceSubmission Create(Guid invoiceId, string providerKey, Guid ettn, string documentNumber,
        int documentKind, bool awaitsBuyerAnswer, DateTime now)
    {
        Guard.Against(string.IsNullOrWhiteSpace(providerKey), "Entegratör gerekli.");
        Guard.Against(ettn == Guid.Empty, "ETTN gerekli.");
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Belge numarası gerekli.");

        return new EInvoiceSubmission
        {
            Id = Guid.CreateVersion7(),
            InvoiceId = invoiceId,
            ProviderKey = providerKey,
            Ettn = ettn,
            DocumentNumber = documentNumber,
            DocumentKind = documentKind,
            AwaitsBuyerAnswer = awaitsBuyerAnswer,
            Status = SubmissionStatus.Queued,
            QueuedAt = now,
            NextAttemptAt = now
        };
    }

    public void MarkSent(string? providerReference, DateTime now)
    {
        EnsureStatus(SubmissionStatus.Queued);
        Status = SubmissionStatus.Processing;
        ProviderReference = providerReference;
        Detail = null;
        SentAt = now;
        StatusChecks = 0;
        NextAttemptAt = now + PollDelay(0);
        LeasedUntil = null;
    }

    /// <summary>A temporary failure: tries again later, and gives up after <see cref="MaxSendAttempts"/>.</summary>
    public void MarkSendFailed(string error, DateTime now)
    {
        EnsureStatus(SubmissionStatus.Queued);
        SendAttempts++;
        Detail = Truncate(error);
        LeasedUntil = null;

        if (SendAttempts >= MaxSendAttempts)
        {
            Status = SubmissionStatus.Failed;
            NextAttemptAt = null;
            return;
        }

        var delay = TimeSpan.FromMinutes(Math.Pow(2, SendAttempts - 1));
        NextAttemptAt = now + (delay < MaxRetryDelay ? delay : MaxRetryDelay);
    }

    /// <summary>The integrator refused the document itself; sending it again cannot help.</summary>
    public void MarkRejectedOnSend(string reason)
    {
        EnsureStatus(SubmissionStatus.Queued);
        SendAttempts++;
        Status = SubmissionStatus.Failed;
        Detail = Truncate(reason);
        NextAttemptAt = null;
        LeasedUntil = null;
    }

    /// <summary>The company changed integrator before this document left; it goes out through the new one.</summary>
    public void AssignProvider(string providerKey)
    {
        Guard.Against(string.IsNullOrWhiteSpace(providerKey), "Entegratör gerekli.");
        if (IsSent)
        {
            throw new DomainException("Gönderilmiş bir belge, onu alan entegratörde kalır.");
        }

        ProviderKey = providerKey;
    }

    /// <summary>
    /// Queues a failed document again, after its problem was fixed. It may never have reached the integrator, or
    /// have failed there afterwards; either way it did not reach its receiver, so it goes out again, written
    /// afresh, under the same number and ETTN. A document the receiver rejected is not failed.
    /// </summary>
    public void Retry(DateTime now)
    {
        if (Status != SubmissionStatus.Failed)
        {
            throw new DomainException("Yalnızca hata alan bir belge yeniden gönderilebilir.");
        }

        Status = SubmissionStatus.Queued;
        SendAttempts = 0;
        Detail = null;
        NextAttemptAt = now;
        SentAt = null;
        ProviderReference = null;
        ProviderStatus = null;
        StatusChecks = 0;
        LastCheckedAt = null;
    }

    public void ApplyStatus(SubmissionStatus status, string? providerStatus, string? detail, DateTime now)
    {
        Guard.Against(status == SubmissionStatus.Queued, "Gönderilmiş bir belge yeniden kuyruğa alınamaz.");
        if (!IsSent)
        {
            throw new DomainException("Belge henüz gönderilmedi.");
        }

        Status = status;
        ProviderStatus = Truncate(providerStatus);
        Detail = Truncate(detail);
        LastCheckedAt = now;
        StatusChecks++;
        LeasedUntil = null;
        NextAttemptAt = IsSettled() || now - SentAt!.Value > StatusFollowUp ? null : now + PollDelay(StatusChecks);
    }

    /// <summary>The status could not be read this time; keeps following it.</summary>
    public void MarkStatusCheckFailed(string error, DateTime now)
    {
        if (!IsSent)
        {
            throw new DomainException("Belge henüz gönderilmedi.");
        }

        StatusChecks++;
        LastCheckedAt = now;
        LeasedUntil = null;
        NextAttemptAt = now - SentAt!.Value > StatusFollowUp ? null : now + PollDelay(StatusChecks);
    }

    /// <summary>
    /// A sent e-archive invoice can be cancelled at GİB while it stands. An e-invoice cannot: its buyer rejects it
    /// or a return invoice undoes it.
    /// </summary>
    public bool CanCancel => DocumentKind == EArchiveKind && IsSent
        && Status is not (SubmissionStatus.Cancelled or SubmissionStatus.Failed or SubmissionStatus.Rejected);

    /// <summary>Records a cancellation the integrator confirmed.</summary>
    public void MarkCancelled(string? reason, DateTime now)
    {
        if (!CanCancel)
        {
            throw new DomainException(DocumentKind == EArchiveKind
                ? $"Bu durumdaki ({Status}) bir e-arşiv fatura iptal edilemez."
                : "Yalnızca e-arşiv faturalar iptal edilebilir; e-fatura alıcısı tarafından reddedilir ya da iade faturasıyla geri alınır.");
        }

        Status = SubmissionStatus.Cancelled;
        Detail = Truncate(string.IsNullOrWhiteSpace(reason) ? null : reason.Trim());
        LastCheckedAt = now;
        LeasedUntil = null;
        NextAttemptAt = null;
    }

    private const int EArchiveKind = 2;

    /// <summary>True when no later status can arrive without someone acting.</summary>
    public bool IsSettled() => Status switch
    {
        SubmissionStatus.Delivered => !AwaitsBuyerAnswer,
        SubmissionStatus.Accepted or SubmissionStatus.Rejected or SubmissionStatus.Failed or SubmissionStatus.Cancelled => true,
        _ => false
    };

    private static TimeSpan PollDelay(int checks)
    {
        var delay = TimeSpan.FromMinutes(Math.Pow(2, Math.Min(checks, 10)));
        return delay < MaxPollDelay ? delay : MaxPollDelay;
    }

    private void EnsureStatus(SubmissionStatus expected)
    {
        if (Status != expected)
        {
            throw new DomainException($"Gönderim durumu {Status}, beklenen {expected}.");
        }
    }

    private static string? Truncate(string? value) => value is { Length: > 1000 } ? value[..1000] : value;
}
