using BuildingBlocks.Domain.Interfaces;

namespace EInvoice.Domain;

/// <summary>
/// How far one company's inbox has been read from its integrator. There is one per company; a worker holds it
/// through <see cref="LeasedUntil"/> while it reads, so two instances never read the same inbox at once.
/// </summary>
public class InboxSync : ICompanyEntity
{
    /// <summary>A company's first sync reaches this far back.</summary>
    public static readonly TimeSpan InitialLookback = TimeSpan.FromDays(30);

    /// <summary>
    /// Each sync reads again this far behind the last one: integrators list some invoices late, and the overlap
    /// also brings recent invoices' status changes.
    /// </summary>
    public static readonly TimeSpan Overlap = TimeSpan.FromDays(2);

    private static readonly TimeSpan MaxFailureDelay = TimeSpan.FromHours(2);

    private InboxSync() { }

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }

    /// <summary>The integrator read last; a change of integrator starts over.</summary>
    public string? ProviderKey { get; private set; }

    /// <summary>Everything received before this has been read.</summary>
    public DateTime? SyncedUntil { get; private set; }

    public DateTime NextSyncAt { get; private set; }
    public DateTime? LeasedUntil { get; private set; }
    public DateTime? LastSyncedAt { get; private set; }
    public int Failures { get; private set; }
    public string? LastError { get; private set; }

    /// <summary>
    /// Everything received before this has been read from the despatch inbox. Kept apart from <see cref="SyncedUntil"/>
    /// so a company whose account does not take e-despatches still gets its invoices.
    /// </summary>
    public DateTime? DespatchesSyncedUntil { get; private set; }

    public string? DespatchError { get; private set; }

    public static InboxSync Create(DateTime now) => new() { Id = Guid.CreateVersion7(), NextSyncAt = now };

    /// <summary>The period the next read covers, for <paramref name="providerKey"/>.</summary>
    public (DateTime From, DateTime To) Window(string providerKey, DateTime now)
    {
        var from = SyncedUntil is { } until && string.Equals(ProviderKey, providerKey, StringComparison.OrdinalIgnoreCase)
            ? until - Overlap
            : now - InitialLookback;
        return (from, now);
    }

    /// <summary>The period the next read of the despatch inbox covers; call it before <see cref="Succeeded"/>.</summary>
    public (DateTime From, DateTime To) DespatchWindow(string providerKey, DateTime now)
    {
        var from = DespatchesSyncedUntil is { } until && string.Equals(ProviderKey, providerKey, StringComparison.OrdinalIgnoreCase)
            ? until - Overlap
            : now - InitialLookback;
        return (from, now);
    }

    public void DespatchesRead(DateTime syncedUntil)
    {
        DespatchesSyncedUntil = syncedUntil;
        DespatchError = null;
    }

    public void DespatchesFailed(string error) => DespatchError = error is { Length: > 1000 } ? error[..1000] : error;

    public void Succeeded(string providerKey, DateTime syncedUntil, DateTime now, TimeSpan interval)
    {
        ProviderKey = providerKey;
        SyncedUntil = syncedUntil;
        LastSyncedAt = now;
        Failures = 0;
        LastError = null;
        NextSyncAt = now + interval;
        LeasedUntil = null;
    }

    /// <summary>Tries again later, backing off while the failures go on.</summary>
    public void Failed(string error, DateTime now, TimeSpan interval)
    {
        Failures++;
        LastError = error is { Length: > 1000 } ? error[..1000] : error;
        var delay = TimeSpan.FromMinutes(Math.Pow(2, Math.Min(Failures, 10)));
        NextSyncAt = now + (delay < interval ? interval : delay > MaxFailureDelay ? MaxFailureDelay : delay);
        LeasedUntil = null;
    }
}
