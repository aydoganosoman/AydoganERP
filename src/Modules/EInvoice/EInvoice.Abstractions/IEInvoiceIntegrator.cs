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

    /// <summary>Sends the document under its own number and ETTN.</summary>
    Task<SendResult> SendAsync(EInvoiceCredentials account, InvoiceDocument document, CancellationToken cancellationToken);

    /// <summary>Returns null when the integrator does not know the ETTN.</summary>
    Task<DocumentStatus?> GetStatusAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken);

    /// <summary>The document as the buyer sees it. Throws <see cref="IntegratorRejectedException"/> when it is unknown.</summary>
    Task<DocumentFile> GetPdfAsync(EInvoiceCredentials account, Guid ettn, EDocumentKind kind,
        CancellationToken cancellationToken);

    /// <summary>GİB's registry entry for a tax number; null when it is not an e-invoice taxpayer.</summary>
    Task<TaxpayerInfo?> FindTaxpayerAsync(EInvoiceCredentials account, string taxNumber, CancellationToken cancellationToken);
}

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
public record TaxpayerInfo(string TaxNumber, string Name, IReadOnlyList<string> Aliases);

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
