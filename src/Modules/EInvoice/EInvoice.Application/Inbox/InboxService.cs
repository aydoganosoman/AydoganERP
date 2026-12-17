using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Abstractions;
using EInvoice.Domain;
using EInvoice.Ubl;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TenantManagement.Contracts;

namespace EInvoice.Application.Inbox;

public class InboxSyncOptions
{
    public const string Section = "EInvoice:Inbox";

    public bool Enabled { get; set; } = true;

    /// <summary>How often each company's inbox is read.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How often the worker looks for companies that are due.</summary>
    public TimeSpan IdleDelay { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How long a sync holds a company's inbox; one that crashed is picked up again after it.</summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Tells the integrator which invoices the ERP has taken, so they no longer show as new there.</summary>
    public bool MarkTaken { get; set; } = true;
}

/// <param name="Busy">Another sync of this company's inbox was running; nothing was read.</param>
public record InboxSyncResult(int Added, int Updated, bool Busy);

/// <summary>
/// The company's received e-invoices: reads them from its integrator into <see cref="IncomingInvoice"/> records,
/// and passes on the PDFs and answers a person asks for. Runs under one company. No database transaction is
/// held while the integrator is called; the sync's lease keeps a second reader away.
/// </summary>
public class InboxService
{
    /// <summary>A guard against an integrator whose paging never ends.</summary>
    private const int MaxPages = 500;

    private readonly IEInvoiceDbContext _db;
    private readonly ITenantDirectory _companies;
    private readonly IPurchaseInvoiceImporter _purchases;
    private readonly IEInvoiceCredentialStore _credentials;
    private readonly IntegratorRegistry _integrators;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _time;
    private readonly InboxSyncOptions _options;
    private readonly ILogger<InboxService> _logger;

    public InboxService(IEInvoiceDbContext db, IEInvoiceCredentialStore credentials, IntegratorRegistry integrators,
        ITenantDirectory companies, IPurchaseInvoiceImporter purchases, ITenantContext tenant, TimeProvider time,
        IOptions<InboxSyncOptions> options, ILogger<InboxService> logger)
    {
        _purchases = purchases;
        _db = db;
        _companies = companies;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
        _options = options.Value;
        _logger = logger;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Reads the inbox if it is due, or at once when <paramref name="force"/> is set. A sync that is already
    /// running is left alone.
    /// </summary>
    public async Task<InboxSyncResult> SyncAsync(bool force, CancellationToken cancellationToken)
    {
        var account = await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken);
        if (account is null)
        {
            if (force)
            {
                throw new DomainException("The company has no active e-invoice account.");
            }

            return new InboxSyncResult(0, 0, false);
        }

        var integrator = _integrators.Find(account.ProviderKey)
            ?? throw new DomainException($"The integrator '{account.ProviderKey}' is not supported.");

        var sync = await LeaseAsync(force, cancellationToken);
        if (sync is null)
        {
            // Forced, it can only have been refused because another sync holds the lease.
            return new InboxSyncResult(0, 0, Busy: force);
        }

        var (from, to) = sync.Window(account.ProviderKey, Now);
        var taxNumber = (await _companies.GetCompanyProfileAsync(RequireTenant(), RequireCompany(), cancellationToken))?.TaxNumber;
        var added = new List<Guid>();
        var updated = 0;
        try
        {
            string? cursor = null;
            for (var page = 0; ; page++)
            {
                if (page == MaxPages)
                {
                    throw new IntegratorUnavailableException($"The integrator listed more than {MaxPages} pages.");
                }

                var result = await integrator.ListInboxAsync(account, new InboxQuery(from, to, cursor, taxNumber), cancellationToken);
                var (pageAdded, pageUpdated) = await StoreAsync(account.ProviderKey, result.Items, cancellationToken);
                added.AddRange(pageAdded);
                updated += pageUpdated;

                if (result.NextCursor is null || result.NextCursor == cursor)
                {
                    break;
                }

                cursor = result.NextCursor;
            }

            sync.Succeeded(account.ProviderKey, to, Now, _options.Interval);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Reading the e-invoice inbox of company {CompanyId} failed", RequireCompany());
            sync.Failed(exception.Message, Now, _options.Interval);
            await SaveAsync(cancellationToken);
            if (force)
            {
                throw;
            }

            return new InboxSyncResult(added.Count, updated, false);
        }

        await SaveAsync(cancellationToken);
        await MarkTakenAsync(integrator, account, added, cancellationToken);
        return new InboxSyncResult(added.Count, updated, false);
    }

    public async Task<IncomingInvoiceDto> RefreshAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        var (account, integrator) = await ConnectAsync(invoice, cancellationToken);
        var status = await CallAsync(() => integrator.GetInboxStatusAsync(account, invoice.Ettn, cancellationToken),
            cancellationToken);

        if (status is not null)
        {
            invoice.ApplyStatus(ToStatus(status.State), status.ProviderStatus, status.Detail, Now);
            await SaveAsync(cancellationToken);
        }

        return IncomingInvoiceDto.From(invoice, Now);
    }

    public async Task<DocumentFile> GetPdfAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        var (account, integrator) = await ConnectAsync(invoice, cancellationToken);
        var file = await CallAsync(() => integrator.GetInboxPdfAsync(account, invoice.Ettn, cancellationToken), cancellationToken);
        return file with { FileName = $"{invoice.DocumentNumber}.pdf" };
    }

    public async Task<DocumentFile> GetUblAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        var (account, integrator) = await ConnectAsync(invoice, cancellationToken);
        var file = await CallAsync(() => integrator.GetInboxUblAsync(account, invoice.Ettn, cancellationToken), cancellationToken);
        return file with { FileName = $"{invoice.DocumentNumber}.xml" };
    }

    /// <summary>
    /// Records the invoice as a purchase invoice from its UBL, once. It is issued when its lines come to the
    /// seller's totals, otherwise kept as a draft with the reasons.
    /// </summary>
    public async Task<PurchaseRecordResult> RecordPurchaseAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        if (invoice.PurchaseInvoiceId is { } recorded)
        {
            return new PurchaseRecordResult(recorded, false, [], IncomingInvoiceDto.From(invoice, Now));
        }

        invoice.EnsureCanRecordPurchase();
        var (account, integrator) = await ConnectAsync(invoice, cancellationToken);
        var ubl = await CallAsync(() => integrator.GetInboxUblAsync(account, invoice.Ettn, cancellationToken), cancellationToken);
        var draft = UblInvoiceReader.Read(ubl.Content);
        if (draft.Ettn != invoice.Ettn)
        {
            throw new IntegratorRejectedException($"The integrator gave the XML of another invoice ({draft.Ettn}).");
        }

        var result = await _purchases.ImportAsync(draft, cancellationToken);
        invoice.LinkPurchase(result.InvoiceId);
        await SaveAsync(cancellationToken);
        return new PurchaseRecordResult(result.InvoiceId, result.Issued, result.Problems, IncomingInvoiceDto.From(invoice, Now));
    }

    /// <summary>Sends the answer through the integrator, then records it.</summary>
    public async Task<IncomingInvoiceDto> AnswerAsync(Guid id, InboxAnswer answer, string? reason, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        var accepted = answer == InboxAnswer.Accept;
        invoice.EnsureCanAnswer(accepted, reason, Now);

        var (account, integrator) = await ConnectAsync(invoice, cancellationToken);
        await CallAsync(async () =>
        {
            await integrator.AnswerInboxAsync(account, invoice.Ettn, answer, reason?.Trim(), cancellationToken);
            return true;
        }, cancellationToken);

        invoice.RecordAnswer(accepted, reason, Now);
        await SaveAsync(cancellationToken);
        return IncomingInvoiceDto.From(invoice, Now);
    }

    /// <summary>Adds the invoices not seen before and refreshes the others; returns the ETTNs added.</summary>
    private async Task<(List<Guid> Added, int Updated)> StoreAsync(string providerKey, IReadOnlyList<InboxItem> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return ([], 0);
        }

        var now = Now;
        var ettns = items.Select(i => i.Ettn).Distinct().ToList();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await _db.IncomingInvoices.Where(i => ettns.Contains(i.Ettn)).ToDictionaryAsync(i => i.Ettn, cancellationToken);

        var added = new List<Guid>();
        var updated = 0;
        foreach (var item in items.DistinctBy(i => i.Ettn))
        {
            if (existing.TryGetValue(item.Ettn, out var invoice))
            {
                invoice.Refresh(item.DocumentNumber, item.Profile, item.InvoiceTypeCode, item.IssueDate, item.ReceivedAt,
                    item.SenderTaxNumber, item.SenderName, item.Currency, item.ExchangeRate, item.TaxExclusiveAmount,
                    item.TaxTotal, item.PayableAmount, now);
                invoice.ApplyStatus(ToStatus(item.Status.State), item.Status.ProviderStatus, item.Status.Detail, now);
                updated++;
                continue;
            }

            _db.IncomingInvoices.Add(IncomingInvoice.Receive(providerKey, item.Ettn, item.DocumentNumber, item.Profile,
                item.InvoiceTypeCode, item.IssueDate, item.ReceivedAt, item.SenderTaxNumber, item.SenderName, item.Currency,
                item.ExchangeRate, item.TaxExclusiveAmount, item.TaxTotal, item.PayableAmount, ToStatus(item.Status.State),
                item.Status.ProviderStatus, item.Status.Detail, now));
            added.Add(item.Ettn);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (added, updated);
    }

    /// <summary>Best effort: an invoice not marked stays "new" at the integrator, which changes nothing here.</summary>
    private async Task MarkTakenAsync(IEInvoiceIntegrator integrator, EInvoiceCredentials account, List<Guid> ettns,
        CancellationToken cancellationToken)
    {
        if (!_options.MarkTaken || ettns.Count == 0)
        {
            return;
        }

        try
        {
            await integrator.MarkInboxTakenAsync(account, ettns, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Marking {Count} received e-invoices taken failed", ettns.Count);
        }
    }

    /// <summary>
    /// Holds the company's sync record, creating it on first use. Returns null when another sync holds it, or when
    /// it is not due and <paramref name="force"/> is not set.
    /// </summary>
    private async Task<InboxSync?> LeaseAsync(bool force, CancellationToken cancellationToken)
    {
        var now = Now;
        await CreateSyncOnceAsync(now, cancellationToken);
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var leaseUntil = now + _options.Lease;
        var leased = await _db.InboxSyncs
            .Where(s => (force || s.NextSyncAt <= now) && (s.LeasedUntil == null || s.LeasedUntil < now))
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.LeasedUntil, leaseUntil), cancellationToken);

        var sync = leased == 1 ? await _db.InboxSyncs.SingleAsync(cancellationToken) : null;
        await transaction.CommitAsync(cancellationToken);
        return sync;
    }

    /// <summary>A company's first sync creates its record; of two that race, the second finds it there.</summary>
    private async Task CreateSyncOnceAsync(DateTime now, CancellationToken cancellationToken)
    {
        await using (var transaction = await _db.Database.BeginTransactionAsync(cancellationToken))
        {
            var exists = await _db.InboxSyncs.AnyAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            if (exists)
            {
                return;
            }
        }

        var sync = InboxSync.Create(now);
        _db.InboxSyncs.Add(sync);
        try
        {
            await SaveAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Created meanwhile by another instance.
        }
        finally
        {
            _db.InboxSyncs.Entry(sync).State = EntityState.Detached;
        }
    }

    private async Task<(EInvoiceCredentials Account, IEInvoiceIntegrator Integrator)> ConnectAsync(IncomingInvoice invoice,
        CancellationToken cancellationToken)
    {
        var account = await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken)
            ?? throw new DomainException("The company has no active e-invoice account.");
        if (!string.Equals(account.ProviderKey, invoice.ProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"This invoice arrived through '{invoice.ProviderKey}', but the company's account is now with '{account.ProviderKey}'.");
        }

        var integrator = _integrators.Find(account.ProviderKey)
            ?? throw new DomainException($"The integrator '{account.ProviderKey}' is not supported.");
        return (account, integrator);
    }

    /// <summary>For calls a person waits on: a refusal reads as a business error, anything else as unavailable.</summary>
    private async Task<T> CallAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (exception is not (IntegratorRejectedException or IntegratorUnavailableException)
                                          && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "E-invoice inbox call failed");
            throw new IntegratorUnavailableException("The integrator could not be reached.", exception);
        }
    }

    private async Task<IncomingInvoice> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        RequireCompany();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var invoice = await _db.IncomingInvoices.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(IncomingInvoice), id);
        await transaction.CommitAsync(cancellationToken);
        return invoice;
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private Guid RequireTenant() => _tenant.TenantId ?? throw new ForbiddenAccessException();

    private Guid RequireCompany() => _tenant.CompanyId ?? throw new ForbiddenAccessException();

    internal static IncomingInvoiceStatus ToStatus(InboxState state) => state switch
    {
        InboxState.Received => IncomingInvoiceStatus.Received,
        InboxState.AwaitingAnswer => IncomingInvoiceStatus.AwaitingAnswer,
        InboxState.Accepted => IncomingInvoiceStatus.Accepted,
        InboxState.Rejected => IncomingInvoiceStatus.Rejected,
        InboxState.Cancelled => IncomingInvoiceStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
    };
}
