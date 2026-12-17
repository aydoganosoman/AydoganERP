namespace Finance.Contracts;

/// <summary>Where an issued document is on its way to GİB. Values match EInvoice.Domain.SubmissionStatus.</summary>
public enum EDocumentSubmissionStatus
{
    Queued = 1,
    Processing = 2,
    Delivered = 3,
    Accepted = 4,
    Rejected = 5,
    Failed = 6,
    Cancelled = 7
}

/// <summary>The e-document side of a Finance document (invoice or despatch), keyed by the document's id.</summary>
public record EDocumentState(
    Guid DocumentId,
    EDocumentSubmissionStatus Status,
    string? ProviderStatus,
    string? Detail,
    DateTime QueuedAt,
    DateTime? SentAt
);

/// <summary>
/// What the e-document module knows about the current company's documents, so Finance lists can show and filter
/// by it. Implemented by the e-document module; Finance works without it (nothing has been sent then).
/// </summary>
public interface IEDocumentStates
{
    Task<IReadOnlyList<EDocumentState>> GetAsync(
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken = default
    );

    /// <summary>Ids of the documents whose submission is in one of <paramref name="statuses"/>; every submitted one when null.</summary>
    Task<IReadOnlyList<Guid>> FindAsync(
        IReadOnlyCollection<EDocumentSubmissionStatus>? statuses,
        CancellationToken cancellationToken = default
    );
}

/// <summary>
/// The parties of the current company's outgoing documents, for modules that refer to them by id only (such as
/// the e-document submissions).
/// </summary>
public interface IDocumentPartyDirectory
{
    /// <summary>Buyer or receiver names by document id, for invoices and despatches alike.</summary>
    Task<IReadOnlyDictionary<Guid, DocumentPartyName>> GetAsync(
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken = default
    );

    /// <summary>Ids of invoices and despatches whose party name or tax number contains <paramref name="text"/>.</summary>
    Task<IReadOnlyList<Guid>> FindAsync(string text, CancellationToken cancellationToken = default);
}

public record DocumentPartyName(string? Name, string? TaxNumber);
