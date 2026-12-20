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
/// <param name="DespatchesAdded">Received e-despatches seen for the first time.</param>
public record InboxSyncResult(int Added, int Updated, bool Busy, int DespatchesAdded = 0);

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
                throw new DomainException("Firmanın aktif bir e-fatura hesabı yok.");
            }

            return new InboxSyncResult(0, 0, false);
        }

        var integrator = _integrators.Find(account.ProviderKey)
            ?? throw new DomainException($"'{account.ProviderKey}' entegratörü desteklenmiyor.");

        var sync = await LeaseAsync(force, cancellationToken);
        if (sync is null)
        {
            // Forced, it can only have been refused because another sync holds the lease.
            return new InboxSyncResult(0, 0, Busy: force);
        }

        var (from, to) = sync.Window(account.ProviderKey, Now);
        var despatchWindow = sync.DespatchWindow(account.ProviderKey, Now);
        var taxNumber = (await _companies.GetCompanyProfileAsync(RequireTenant(), RequireCompany(), cancellationToken))?.TaxNumber;
        var added = new List<Guid>();
        var updated = 0;
        var despatchesAdded = 0;
        try
        {
            string? cursor = null;
            for (var page = 0; ; page++)
            {
                if (page == MaxPages)
                {
                    throw new IntegratorUnavailableException($"Entegratör {MaxPages} sayfadan fazla listeledi.");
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

            despatchesAdded = await SyncDespatchesAsync(integrator, account, sync, despatchWindow, taxNumber, cancellationToken);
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
        return new InboxSyncResult(added.Count, updated, false, despatchesAdded);
    }

    /// <summary>
    /// Reads the despatch inbox after the invoices. Its failure is kept on the sync record and does not hold the
    /// invoices back: many accounts take e-invoices but not e-despatches.
    /// </summary>
    private async Task<int> SyncDespatchesAsync(IEInvoiceIntegrator integrator, EInvoiceCredentials account, InboxSync sync,
        (DateTime From, DateTime To) window, string? taxNumber, CancellationToken cancellationToken)
    {
        var added = 0;
        try
        {
            string? cursor = null;
            for (var page = 0; ; page++)
            {
                if (page == MaxPages)
                {
                    throw new IntegratorUnavailableException($"Entegratör {MaxPages} sayfadan fazla irsaliye listeledi.");
                }

                var result = await integrator.ListDespatchInboxAsync(account,
                    new InboxQuery(window.From, window.To, cursor, taxNumber), cancellationToken);
                added += await StoreDespatchesAsync(account.ProviderKey, result.Items, cancellationToken);
                if (result.NextCursor is null || result.NextCursor == cursor)
                {
                    break;
                }

                cursor = result.NextCursor;
            }

            sync.DespatchesRead(window.To);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Reading the e-despatch inbox of company {CompanyId} failed", RequireCompany());
            sync.DespatchesFailed(exception.Message);
        }

        return added;
    }

    private async Task<int> StoreDespatchesAsync(string providerKey, IReadOnlyList<DespatchInboxItem> items,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return 0;
        }

        var now = Now;
        var ettns = items.Select(i => i.Ettn).Distinct().ToList();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await _db.IncomingDespatches.Where(d => ettns.Contains(d.Ettn)).ToDictionaryAsync(d => d.Ettn, cancellationToken);

        var added = 0;
        foreach (var item in items.DistinctBy(i => i.Ettn))
        {
            if (existing.TryGetValue(item.Ettn, out var despatch))
            {
                despatch.Refresh(item.DocumentNumber, item.IssueDate, item.ReceivedAt, item.SenderTaxNumber, item.SenderName, now);
                despatch.ApplyStatus(ToStatus(item.State), item.ProviderStatus, now);
                continue;
            }

            _db.IncomingDespatches.Add(IncomingDespatch.Receive(providerKey, item.Ettn, item.DocumentNumber, item.IssueDate,
                item.ReceivedAt, item.SenderTaxNumber, item.SenderName, ToStatus(item.State), item.ProviderStatus, now));
            added++;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return added;
    }

    public async Task<DocumentFile> GetDespatchPdfAsync(Guid id, CancellationToken cancellationToken)
    {
        var despatch = await LoadDespatchAsync(id, cancellationToken);
        var (account, integrator) = await ConnectAsync(despatch.ProviderKey, cancellationToken);
        var file = await CallAsync(() => integrator.GetDespatchInboxPdfAsync(account, despatch.Ettn, cancellationToken), cancellationToken);
        return file with { FileName = $"{despatch.DocumentNumber}.pdf" };
    }

    public async Task<DocumentFile> GetDespatchUblAsync(Guid id, CancellationToken cancellationToken)
    {
        var despatch = await LoadDespatchAsync(id, cancellationToken);
        var (account, integrator) = await ConnectAsync(despatch.ProviderKey, cancellationToken);
        var file = await CallAsync(() => integrator.GetDespatchInboxUblAsync(account, despatch.Ettn, cancellationToken), cancellationToken);
        return file with { FileName = $"{despatch.DocumentNumber}.xml" };
    }

    /// <summary>The despatch's lines from its UBL, for the person who writes the receipt advice.</summary>
    public async Task<IReadOnlyList<ReceivedDespatchLine>> GetDespatchLinesAsync(Guid id, CancellationToken cancellationToken)
    {
        var despatch = await LoadDespatchAsync(id, cancellationToken);
        var (account, integrator) = await ConnectAsync(despatch.ProviderKey, cancellationToken);
        return (await ReadDespatchAsync(despatch, account, integrator, cancellationToken)).Lines;
    }

    /// <summary>
    /// Sends the receipt advice, then records it. A line left out was received in full; the quantities given are
    /// checked against the despatch's own lines.
    /// </summary>
    public async Task<IncomingDespatchDto> SendReceiptAdviceAsync(Guid id, DateTime deliveredAt, string? note,
        IReadOnlyList<ReceiptLineInput> lines, CancellationToken cancellationToken)
    {
        var despatch = await LoadDespatchAsync(id, cancellationToken);
        despatch.EnsureCanAnswer(deliveredAt, Now);
        var (account, integrator) = await ConnectAsync(despatch.ProviderKey, cancellationToken);
        var received = await ReadDespatchAsync(despatch, account, integrator, cancellationToken);

        var given = lines.ToDictionary(l => l.LineId.Trim(), StringComparer.Ordinal);
        var unknown = given.Keys.Except(received.Lines.Select(l => l.LineId)).ToList();
        if (unknown.Count > 0)
        {
            throw new DomainException($"İrsaliyede şu satır yok: {string.Join(", ", unknown)}.");
        }

        var adviceLines = received.Lines.Select(line => given.TryGetValue(line.LineId, out var answer)
                ? new ReceiptAdviceLine(line.LineId, line.ItemName, line.UnitCode, answer.ReceivedQuantity, answer.RejectedQuantity,
                    answer.ShortQuantity, answer.OversupplyQuantity, string.IsNullOrWhiteSpace(answer.RejectReason) ? null : answer.RejectReason.Trim())
                : new ReceiptAdviceLine(line.LineId, line.ItemName, line.UnitCode, line.Quantity, 0, 0, 0, null))
            .ToList();
        foreach (var line in adviceLines)
        {
            Guard.Against(line.RejectedQuantity > 0 && line.RejectReason is null, $"Satır {line.LineId}: ret için bir gerekçe gerekli.");
            Guard.Against(line.ReceivedQuantity + line.RejectedQuantity + line.ShortQuantity == 0,
                $"Satır {line.LineId}: ne kadarının teslim alındığını, reddedildiğini ya da eksik geldiğini belirtin.");
        }

        var taxNumber = (await _companies.GetCompanyProfileAsync(RequireTenant(), RequireCompany(), cancellationToken))?.TaxNumber;
        var advice = new ReceiptAdvice(despatch.Ettn, despatch.DocumentNumber, Guid.NewGuid(), Now, deliveredAt.ToUniversalTime(),
            string.IsNullOrWhiteSpace(note) ? null : note.Trim(), taxNumber, adviceLines);
        var reference = await CallAsync(() => integrator.SendReceiptAdviceAsync(account, advice, cancellationToken), cancellationToken);

        despatch.RecordReceipt(advice.DeliveredAtUtc, advice.Note, reference, Now);
        await SaveAsync(cancellationToken);
        return IncomingDespatchDto.From(despatch, Now);
    }

    private async Task<ReceivedDespatch> ReadDespatchAsync(IncomingDespatch despatch, EInvoiceCredentials account,
        IEInvoiceIntegrator integrator, CancellationToken cancellationToken)
    {
        var ubl = await CallAsync(() => integrator.GetDespatchInboxUblAsync(account, despatch.Ettn, cancellationToken), cancellationToken);
        var received = UblDespatchReader.Read(ubl.Content);
        if (received.Ettn != despatch.Ettn)
        {
            throw new IntegratorRejectedException($"Entegratör başka bir irsaliyenin XML'ini verdi ({received.Ettn}).");
        }

        return received;
    }

    private async Task<IncomingDespatch> LoadDespatchAsync(Guid id, CancellationToken cancellationToken)
    {
        RequireCompany();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var despatch = await _db.IncomingDespatches.FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(IncomingDespatch), id);
        await transaction.CommitAsync(cancellationToken);
        return despatch;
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
    public async Task<PurchaseRecordResult> RecordPurchaseAsync(Guid id, Guid? customerId,
        IReadOnlyList<PurchaseLineChoice>? choices, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        if (invoice.PurchaseInvoiceId is { } recorded)
        {
            return new PurchaseRecordResult(recorded, false, [], IncomingInvoiceDto.From(invoice, Now));
        }

        invoice.EnsureCanRecordPurchase();
        var draft = await ReadDraftAsync(invoice, cancellationToken);
        var result = await _purchases.ImportAsync(draft, customerId, choices, cancellationToken);
        invoice.LinkPurchase(result.InvoiceId);
        await SaveAsync(cancellationToken);
        return new PurchaseRecordResult(result.InvoiceId, result.Issued, result.Problems, IncomingInvoiceDto.From(invoice, Now));
    }

    /// <summary>What recording the invoice would take: its seller and lines, with the products already known.</summary>
    public async Task<PurchasePreview> PreviewPurchaseAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await LoadAsync(id, cancellationToken);
        invoice.EnsureCanRecordPurchase();
        var draft = await ReadDraftAsync(invoice, cancellationToken);
        var known = (await _purchases.MatchAsync(draft, cancellationToken)).ToDictionary(c => c.LineNumber);
        var seller = draft.Seller;
        return new PurchasePreview(
            new PurchasePreviewSupplier(seller.TaxNumber, seller.Name, seller.TaxOffice, seller.City, seller.District,
                seller.AddressLine, seller.Email, seller.Phone),
            draft.Lines.Select((l, index) =>
            {
                var match = known.GetValueOrDefault(index + 1);
                return new PurchasePreviewLine(index + 1, l.ProductCode, l.Description, l.UnitCode, l.Quantity, l.UnitPrice,
                    match?.ProductId, match?.NoProduct ?? false);
            }).ToList());
    }

    private async Task<PurchaseInvoiceDraft> ReadDraftAsync(IncomingInvoice invoice, CancellationToken cancellationToken)
    {
        var (account, integrator) = await ConnectAsync(invoice, cancellationToken);
        var ubl = await CallAsync(() => integrator.GetInboxUblAsync(account, invoice.Ettn, cancellationToken), cancellationToken);
        var draft = UblInvoiceReader.Read(ubl.Content);
        return draft.Ettn == invoice.Ettn
            ? draft
            : throw new IntegratorRejectedException($"Entegratör başka bir faturanın XML'ini verdi ({draft.Ettn}).");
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

    private Task<(EInvoiceCredentials Account, IEInvoiceIntegrator Integrator)> ConnectAsync(IncomingInvoice invoice,
        CancellationToken cancellationToken) => ConnectAsync(invoice.ProviderKey, cancellationToken);

    private async Task<(EInvoiceCredentials Account, IEInvoiceIntegrator Integrator)> ConnectAsync(string providerKey,
        CancellationToken cancellationToken)
    {
        var account = await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken)
            ?? throw new DomainException("Firmanın aktif bir e-fatura hesabı yok.");
        if (!string.Equals(account.ProviderKey, providerKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                $"Bu belge '{providerKey}' üzerinden geldi, ancak firmanın hesabı artık '{account.ProviderKey}' entegratöründe.");
        }

        var integrator = _integrators.Find(account.ProviderKey)
            ?? throw new DomainException($"'{account.ProviderKey}' entegratörü desteklenmiyor.");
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
            throw new IntegratorUnavailableException("Entegratöre ulaşılamadı.", exception);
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

    internal static IncomingDespatchStatus ToStatus(DespatchInboxState state) => state switch
    {
        DespatchInboxState.AwaitingReceipt => IncomingDespatchStatus.AwaitingReceipt,
        DespatchInboxState.Answered => IncomingDespatchStatus.Answered,
        DespatchInboxState.Cancelled => IncomingDespatchStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
    };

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
